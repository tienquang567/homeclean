using HomeCleaning.Application.Common;
using HomeCleaning.Application.Interfaces;
using HomeCleaning.Application.Wallet;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Bookings;

/// <summary>Admin xem moi don va huy cuong che don chua bat dau (BK-09, D51). Doi trang thai qua BookingStateMachine.</summary>
public class AdminBookingService
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _time;
    private readonly WalletOptions _wallet;

    public AdminBookingService(IAppDbContext db, TimeProvider time, WalletOptions wallet)
    {
        _db = db;
        _time = time;
        _wallet = wallet;
    }

    public Task<PagedResult<AdminBookingListItem>> ListAsync(AdminBookingQuery query, CancellationToken ct)
    {
        var q = _db.Bookings.AsNoTracking().AsQueryable();
        if (query.Status is { } status) q = q.Where(b => b.Status == status);
        if (query.DistrictId is { } districtId) q = q.Where(b => b.DistrictId == districtId);
        if (query.CustomerId is { } customerId) q = q.Where(b => b.CustomerId == customerId);
        if (query.WorkerId is { } workerId) q = q.Where(b => b.WorkerId == workerId);
        if (query.AwaitingTransfer)
            q = q.Where(b => b.Status == BookingStatus.Completed && b.PaymentMethod == PaymentMethod.BankTransfer
                             && b.PaymentStatus == PaymentStatus.Unpaid);
        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.Trim();
            q = q.Where(b => b.BookingCode.Contains(term) || b.Customer.FullName.Contains(term)
                             || b.ContactName.Contains(term) || b.ContactPhone.Contains(term));
        }

        return q.OrderByDescending(b => b.CreatedAt).ThenByDescending(b => b.Id)
            .Select(b => new AdminBookingListItem
            {
                Id = b.Id,
                BookingCode = b.BookingCode,
                ServiceName = b.ServiceName,
                Status = b.Status,
                ScheduledStart = b.ScheduledStart,
                ScheduledEnd = b.ScheduledEnd,
                DistrictName = b.District.Name,
                TotalPrice = b.TotalPrice,
                PaymentMethod = b.PaymentMethod,
                PaymentStatus = b.PaymentStatus,
                CustomerId = b.CustomerId,
                CustomerName = b.Customer.FullName,
                WorkerId = b.WorkerId,
                WorkerName = b.Worker != null ? b.Worker.User.FullName : null,
                CreatedAt = b.CreatedAt
            })
            .ToPagedAsync(query, ct);
    }

    public async Task<AdminBookingDetailDto> GetAsync(int bookingId, CancellationToken ct)
    {
        var b = await _db.Bookings.AsNoTracking()
            .Include(x => x.District)
            .Include(x => x.Customer)
            .Include(x => x.Worker!).ThenInclude(w => w.User)
            .FirstOrDefaultAsync(x => x.Id == bookingId, ct)
            ?? throw NotFound();
        var settled = await _db.WalletTransactions.AsNoTracking().Where(t => t.BookingId == b.Id)
            .Select(t => (decimal?)t.CommissionAmount).FirstOrDefaultAsync(ct);

        return new AdminBookingDetailDto
        {
            Id = b.Id,
            BookingCode = b.BookingCode,
            ServiceId = b.ServiceId,
            ServiceName = b.ServiceName,
            PricingType = b.PricingType,
            Quantity = b.Quantity,
            UnitPrice = b.UnitPrice,
            TotalPrice = b.TotalPrice,
            Status = b.Status,
            ScheduledStart = b.ScheduledStart,
            ScheduledEnd = b.ScheduledEnd,
            DistrictId = b.DistrictId,
            DistrictName = b.District.Name,
            AddressDetail = b.AddressDetail,
            Latitude = b.Latitude,
            Longitude = b.Longitude,
            ContactName = b.ContactName,
            ContactPhone = b.ContactPhone,
            Note = b.Note,
            PaymentMethod = b.PaymentMethod,
            PaymentStatus = b.PaymentStatus,
            CustomerId = b.CustomerId,
            CustomerName = b.Customer.FullName,
            CustomerEmail = b.Customer.Email,
            CustomerPhone = b.Customer.Phone,
            WorkerId = b.WorkerId,
            WorkerName = b.Worker?.User.FullName,
            WorkerPhone = b.Worker?.User.Phone,
            CreatedAt = b.CreatedAt,
            ExpiresAt = b.ExpiresAt,
            AcceptedAt = b.AcceptedAt,
            CompletedAt = b.CompletedAt,
            PaidAt = b.PaidAt,
            CancelReason = b.CancelReason,
            CancelledBy = b.CancelledBy,
            CanCancel = b.Status is BookingStatus.Pending or BookingStatus.Confirmed,
            CanConfirmTransfer = WalletRules.AwaitingTransfer(b),
            CommissionAmount = WalletRules.DisplayCommission(b, settled, _wallet.CommissionRate),
            Review = await _db.Reviews.AsNoTracking().Where(r => r.BookingId == b.Id)
                .Select(r => new ReviewDto
                {
                    Id = r.Id, Rating = r.Rating, Comment = r.Comment, IsVisible = r.IsVisible, CreatedAt = r.CreatedAt
                })
                .FirstOrDefaultAsync(ct),
            History = await BookingQueries.LoadHistoryAsync(_db, b.Id, ct)
        };
    }

    /// <summary>Huy cuong che (D51): Pending/Confirmed, khong gioi han 4h, ly do bat buoc (da kiem tra o request).</summary>
    public async Task<AdminBookingDetailDto> CancelAsync(int adminId, int bookingId, string reason, CancellationToken ct)
    {
        var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId, ct) ?? throw NotFound();
        if (booking.Status is not (BookingStatus.Pending or BookingStatus.Confirmed))
            throw BookingStateMachine.InvalidTransition("Chỉ huỷ được đơn đang tìm nhân viên hoặc đã có nhân viên nhận nhưng chưa bắt đầu.");

        var note = reason.Trim();
        BookingStateMachine.Transition(booking, BookingStatus.Cancelled, adminId, note, _time.GetUtcNow().UtcDateTime);
        booking.CancelledBy = CancelledBy.Admin;
        booking.CancelReason = note;

        return await SaveAsync(bookingId, ct);
    }

    /// <summary>HomeClean da nhan tien chuyen khoan (D56): don -> Paid va cong 95% vao vi nhan vien trong cung lan luu.</summary>
    public async Task<AdminBookingDetailDto> ConfirmTransferAsync(int bookingId, CancellationToken ct)
    {
        var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId, ct) ?? throw NotFound();
        if (!WalletRules.AwaitingTransfer(booking))
            throw BookingStateMachine.InvalidTransition("Chỉ xác nhận được đơn chuyển khoản đã hoàn thành và chưa thanh toán.");

        var now = _time.GetUtcNow().UtcDateTime;
        booking.PaymentStatus = PaymentStatus.Paid;
        booking.PaidAt = now;
        booking.UpdatedAt = now;
        _db.WalletTransactions.Add(WalletRules.Settle(booking, _wallet.CommissionRate, now));
        return await SaveAsync(bookingId, ct);
    }

    private async Task<AdminBookingDetailDto> SaveAsync(int bookingId, CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw BookingStateMachine.InvalidTransition("Đơn vừa thay đổi trạng thái. Vui lòng tải lại trang rồi thử lại.");
        }
        return await GetAsync(bookingId, ct);
    }

    private static AppException NotFound() => AppException.NotFound("Không tìm thấy đơn.");
}
