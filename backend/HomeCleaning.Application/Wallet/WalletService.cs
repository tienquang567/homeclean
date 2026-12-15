using HomeCleaning.Application.Common;
using HomeCleaning.Application.Interfaces;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Wallet;

/// <summary>Vi cua nhan vien (D56): so du, lich su, gui yeu cau nap/rut. Khong doi Approved (Suspended van rut duoc).</summary>
public class WalletService
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _time;
    private readonly WalletOptions _options;

    public WalletService(IAppDbContext db, TimeProvider time, WalletOptions options)
    {
        _db = db;
        _time = time;
        _options = options;
    }

    public async Task<WalletSummaryDto> GetSummaryAsync(int workerId, CancellationToken ct)
    {
        var mine = _db.WalletTransactions.AsNoTracking().Where(t => t.WorkerId == workerId);
        var pending = await _db.WalletRequests.AsNoTracking()
            .Where(r => r.WorkerId == workerId && r.Status == WalletRequestStatus.Pending)
            .Select(r => new { r.Type, r.Amount }).ToListAsync(ct);
        var balance = await BalanceAsync(_db, workerId, ct);
        return new WalletSummaryDto
        {
            Balance = balance,
            MaxDebt = _options.MaxDebt,
            ReachedDebtLimit = WalletRules.ReachedDebtLimit(balance, _options.MaxDebt),
            CommissionRate = _options.CommissionRate,
            TotalCommission = await mine.SumAsync(t => t.CommissionAmount, ct),
            TotalGross = await mine.SumAsync(t => t.GrossAmount, ct),
            SettledBookings = await mine.CountAsync(t => t.BookingId != null, ct),
            TotalWithdrawn = -await mine.Where(t => t.Type == WalletTransactionType.Withdrawal).SumAsync(t => t.Amount, ct),
            PendingDeposit = pending.Where(p => p.Type == WalletRequestType.Deposit).Sum(p => p.Amount),
            PendingWithdrawal = pending.Where(p => p.Type == WalletRequestType.Withdrawal).Sum(p => p.Amount),
            MinRequestAmount = _options.MinRequestAmount,
            BankInfo = await BankInfoAsync(workerId, ct),
            PlatformBankInfo = _options.PlatformBankInfo
        };
    }

    public Task<PagedResult<WalletTransactionDto>> ListTransactionsAsync(int workerId, PageQuery query, CancellationToken ct) =>
        _db.WalletTransactions.AsNoTracking().Where(t => t.WorkerId == workerId)
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
            .Select(t => new WalletTransactionDto
            {
                Id = t.Id,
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

    public Task<PagedResult<WalletRequestDto>> ListRequestsAsync(int workerId, PageQuery query, CancellationToken ct) =>
        _db.WalletRequests.AsNoTracking().Where(r => r.WorkerId == workerId)
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Select(r => new WalletRequestDto
            {
                Id = r.Id, Type = r.Type, Amount = r.Amount, Status = r.Status, BankInfo = r.BankInfo,
                AdminNote = r.AdminNote, CreatedAt = r.CreatedAt, ProcessedAt = r.ProcessedAt
            })
            .ToPagedAsync(query, ct);

    public async Task<WalletRequestDto> CreateRequestAsync(int workerId, CreateWalletRequest req, CancellationToken ct)
    {
        var type = req.Type!.Value;
        if (await HasPendingAsync(workerId, type, ct)) throw AlreadyPending();

        string? bankInfo = null;
        if (type == WalletRequestType.Withdrawal)
        {
            bankInfo = await BankInfoAsync(workerId, ct);
            if (string.IsNullOrWhiteSpace(bankInfo))
                throw AppException.Conflict("WALLET_BANK_INFO_REQUIRED", "Hãy nhập tài khoản nhận tiền trong hồ sơ nhân viên trước khi rút.");
            if (req.Amount > await BalanceAsync(_db, workerId, ct))
                throw AppException.Conflict("WALLET_INSUFFICIENT_BALANCE", "Số tiền rút lớn hơn số dư trong ví.");
        }

        var request = new WalletRequest
        {
            WorkerId = workerId, Type = type, Amount = req.Amount, BankInfo = bankInfo, CreatedAt = _time.GetUtcNow().UtcDateTime
        };
        _db.WalletRequests.Add(request);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Bam gui hai lan cung luc: chi muc duy nhat chan lan sau
            if (await HasPendingAsync(workerId, type, ct)) throw AlreadyPending();
            throw;
        }
        return new WalletRequestDto
        {
            Id = request.Id, Type = type, Amount = request.Amount, Status = request.Status, BankInfo = bankInfo, CreatedAt = request.CreatedAt
        };
    }

    internal static Task<decimal> BalanceAsync(IAppDbContext db, int workerId, CancellationToken ct) =>
        db.WalletTransactions.Where(t => t.WorkerId == workerId).SumAsync(t => t.Amount, ct);

    private Task<string?> BankInfoAsync(int workerId, CancellationToken ct) =>
        _db.WorkerProfiles.Where(w => w.UserId == workerId).Select(w => w.BankInfo).FirstOrDefaultAsync(ct);

    private Task<bool> HasPendingAsync(int workerId, WalletRequestType type, CancellationToken ct) =>
        _db.WalletRequests.AnyAsync(r => r.WorkerId == workerId && r.Type == type && r.Status == WalletRequestStatus.Pending, ct);

    private static AppException AlreadyPending() =>
        AppException.Conflict("WALLET_REQUEST_PENDING", "Bạn đang có một yêu cầu cùng loại chờ duyệt. Vui lòng chờ quản trị viên xử lý.");
}
