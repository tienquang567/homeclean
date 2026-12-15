using HomeCleaning.Application.Bookings;
using HomeCleaning.Application.Common;
using HomeCleaning.Application.Interfaces;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Wallet;

/// <summary>Admin (D56): hoa hong thu duoc, so du cac vi, duyet/tu choi yeu cau nap-rut.</summary>
public class AdminWalletService
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _time;
    private readonly WalletOptions _options;
    private readonly BookingOptions _booking;

    public AdminWalletService(IAppDbContext db, TimeProvider time, WalletOptions options, BookingOptions booking)
    {
        _db = db;
        _time = time;
        _options = options;
        _booking = booking;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    public async Task<AdminWalletSummaryDto> GetSummaryAsync(CancellationToken ct)
    {
        var local = Now + _booking.Offset;
        var monthStart = DateTime.SpecifyKind(new DateTime(local.Year, local.Month, 1) - _booking.Offset, DateTimeKind.Utc);
        var settled = _db.WalletTransactions.AsNoTracking().Where(t => t.BookingId != null);
        var balances = await _db.WalletTransactions.AsNoTracking().GroupBy(t => t.WorkerId)
            .Select(g => g.Sum(t => t.Amount)).ToListAsync(ct);
        return new AdminWalletSummaryDto
        {
            CommissionRate = _options.CommissionRate,
            TotalCommission = await settled.SumAsync(t => t.CommissionAmount, ct),
            MonthCommission = await settled.Where(t => t.CreatedAt >= monthStart).SumAsync(t => t.CommissionAmount, ct),
            TotalGross = await settled.SumAsync(t => t.GrossAmount, ct),
            SettledBookings = await settled.CountAsync(ct),
            OwedToWorkers = balances.Where(b => b > 0).Sum(),
            OwedByWorkers = -balances.Where(b => b < 0).Sum(),
            PendingRequests = await _db.WalletRequests.CountAsync(r => r.Status == WalletRequestStatus.Pending, ct),
            PendingTransfers = await _db.Bookings.CountAsync(b => b.Status == BookingStatus.Completed
                && b.PaymentMethod == PaymentMethod.BankTransfer && b.PaymentStatus == PaymentStatus.Unpaid, ct)
        };
    }

    public Task<PagedResult<AdminWalletRequestDto>> ListRequestsAsync(AdminWalletRequestQuery query, CancellationToken ct)
    {
        var q = _db.WalletRequests.AsNoTracking().AsQueryable();
        if (query.Status is { } status) q = q.Where(r => r.Status == status);

        // Dang cho: gui truoc xu ly truoc; con lai: moi nhat truoc
        q = query.Status == WalletRequestStatus.Pending
            ? q.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id)
            : q.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id);
        return Project(q).ToPagedAsync(query, ct);
    }

    public async Task<AdminWalletRequestDto> ApproveAsync(int adminId, int requestId, CancellationToken ct)
    {
        var request = await LoadPendingAsync(requestId, ct);
        if (request.Type == WalletRequestType.Withdrawal
            && request.Amount > await WalletService.BalanceAsync(_db, request.WorkerId, ct))
            throw AppException.Conflict("WALLET_INSUFFICIENT_BALANCE",
                "Số dư của nhân viên không còn đủ để rút số tiền này. Hãy từ chối và báo nhân viên gửi lại.");

        var now = Process(request, WalletRequestStatus.Approved, adminId);
        _db.WalletTransactions.Add(WalletRules.FromRequest(request, now));
        return await SaveAsync(requestId, ct);
    }

    public async Task<AdminWalletRequestDto> RejectAsync(int adminId, int requestId, string reason, CancellationToken ct)
    {
        var request = await LoadPendingAsync(requestId, ct);
        Process(request, WalletRequestStatus.Rejected, adminId);
        request.AdminNote = reason.Trim();
        return await SaveAsync(requestId, ct);
    }

    public Task<PagedResult<AdminWalletTransactionDto>> ListTransactionsAsync(AdminWalletTransactionQuery query, CancellationToken ct)
    {
        var q = _db.WalletTransactions.AsNoTracking().AsQueryable();
        if (query.WorkerId is { } workerId) q = q.Where(t => t.WorkerId == workerId);
        return q.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
            .Select(t => new AdminWalletTransactionDto
            {
                Id = t.Id,
                WorkerId = t.WorkerId,
                WorkerName = t.Worker.User.FullName,
                Type = t.Type,
                Amount = t.Amount,
                BookingId = t.BookingId,
                BookingCode = t.Booking != null ? t.Booking.BookingCode : null,
                ServiceName = t.Booking != null ? t.Booking.ServiceName : null,
                GrossAmount = t.GrossAmount,
                CommissionRate = t.CommissionRate,
                CommissionAmount = t.CommissionAmount,
                CreatedAt = t.CreatedAt
            })
            .ToPagedAsync(query, ct);
    }

    /// <summary>Vi cua tung nhan vien, no nhieu nhat truoc.</summary>
    public Task<PagedResult<AdminWorkerWalletDto>> ListWorkersAsync(PageQuery query, CancellationToken ct) =>
        _db.WorkerProfiles.AsNoTracking()
            .Select(w => new AdminWorkerWalletDto
            {
                WorkerId = w.UserId,
                FullName = w.User.FullName,
                Phone = w.User.Phone,
                Balance = _db.WalletTransactions.Where(t => t.WorkerId == w.UserId).Sum(t => t.Amount),
                TotalCommission = _db.WalletTransactions.Where(t => t.WorkerId == w.UserId).Sum(t => t.CommissionAmount),
                SettledBookings = _db.WalletTransactions.Count(t => t.WorkerId == w.UserId && t.BookingId != null)
            })
            .OrderBy(w => w.Balance).ThenBy(w => w.WorkerId)
            .ToPagedAsync(query, ct);

    // ================= Ho tro =================

    private IQueryable<AdminWalletRequestDto> Project(IQueryable<WalletRequest> q) => q.Select(r => new AdminWalletRequestDto
    {
        Id = r.Id,
        WorkerId = r.WorkerId,
        WorkerName = r.Worker.User.FullName,
        WorkerPhone = r.Worker.User.Phone,
        Type = r.Type,
        Amount = r.Amount,
        Status = r.Status,
        BankInfo = r.BankInfo,
        AdminNote = r.AdminNote,
        CreatedAt = r.CreatedAt,
        ProcessedAt = r.ProcessedAt,
        Balance = _db.WalletTransactions.Where(t => t.WorkerId == r.WorkerId).Sum(t => t.Amount)
    });

    private async Task<WalletRequest> LoadPendingAsync(int id, CancellationToken ct)
    {
        var request = await _db.WalletRequests.FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw AppException.NotFound("Không tìm thấy yêu cầu.");
        return request.Status == WalletRequestStatus.Pending ? request : throw Processed();
    }

    private DateTime Process(WalletRequest request, WalletRequestStatus status, int adminId)
    {
        var now = Now;
        request.Status = status;
        request.ProcessedAt = now;
        request.ProcessedByUserId = adminId;
        return now;
    }

    private async Task<AdminWalletRequestDto> SaveAsync(int requestId, CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Processed(); // Admin bam hai lan / hai Admin cung xu ly
        }
        return await Project(_db.WalletRequests.AsNoTracking().Where(r => r.Id == requestId)).SingleAsync(ct);
    }

    private static AppException Processed() =>
        AppException.Conflict("WALLET_REQUEST_PROCESSED", "Yêu cầu này đã được xử lý. Vui lòng tải lại trang.");
}
