using HomeCleaning.Application.Common;
using HomeCleaning.Application.Interfaces;
using HomeCleaning.Application.Wallet;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Bookings;

/// <summary>Don cua khach: tinh thu gia, dat, xem, huy (BK-01, BK-02, BK-03; D40-D42). Khach khong chon nhan vien.</summary>
public class CustomerBookingService
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _time;
    private readonly BookingOptions _options;
    private readonly WalletOptions _wallet;

    public CustomerBookingService(IAppDbContext db, TimeProvider time, BookingOptions options, WalletOptions wallet)
    {
        _db = db;
        _time = time;
        _options = options;
        _wallet = wallet;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    private static readonly BookingStatus[] WorkerVisibleStatuses =
        [BookingStatus.Confirmed, BookingStatus.InProgress, BookingStatus.Completed];

    // ================= Tinh thu gia (BK-9) =================

    public async Task<QuoteResponse> QuoteAsync(int customerId, QuoteBookingRequest req, CancellationToken ct)
    {
        var service = await LoadBookableServiceAsync(req.ServiceId, ct);
        var now = Now;
        var calc = BookingRules.Calculate(service, req.Quantity, req.ScheduledStart!.Value, now, _options);
        await EnsureUnderPendingLimitAsync(customerId, ct); // bao som de khach khong dien form vo ich

        return new QuoteResponse
        {
            ServiceId = service.Id,
            ServiceName = service.Name,
            PricingType = service.PricingType,
            UnitPrice = calc.UnitPrice,
            Quantity = calc.Quantity,
            TotalPrice = calc.TotalPrice,
            DurationMinutes = calc.TotalMinutes,
            ScheduledStart = calc.StartUtc,
            ScheduledEnd = calc.EndUtc,
            ExpiresAt = calc.ExpiresAtUtc
        };
    }

    // ================= Dat don (BK-01) =================

    public async Task<BookingDetailDto> CreateAsync(int customerId, CreateBookingRequest req, CancellationToken ct)
    {
        var service = await LoadBookableServiceAsync(req.ServiceId, ct);
        if (!await _db.Districts.AnyAsync(d => d.Id == req.DistrictId, ct))
            throw AppException.BadRequest("VALIDATION_FAILED", "Khu vực không hợp lệ.");

        var now = Now;
        var calc = BookingRules.Calculate(service, req.Quantity, req.ScheduledStart!.Value, now, _options);
        await EnsureUnderPendingLimitAsync(customerId, ct);

        var booking = new Booking
        {
            BookingCode = await NewUniqueCodeAsync(now, ct),
            CustomerId = customerId,          // tu token, khong tu body
            WorkerId = null,                  // chua ai nhan (D28, D40)
            ServiceId = service.Id,
            // Snapshot gia tai thoi diem dat (D01): Admin doi gia sau nay khong anh huong don nay
            ServiceName = service.Name,
            PricingType = service.PricingType,
            UnitPrice = calc.UnitPrice,
            Quantity = calc.Quantity,
            TotalPrice = calc.TotalPrice,
            ScheduledStart = calc.StartUtc,
            ScheduledEnd = calc.EndUtc,
            ExpiresAt = calc.ExpiresAtUtc,
            DistrictId = req.DistrictId,
            AddressDetail = req.AddressDetail.Trim(),
            Latitude = req.Latitude,
            Longitude = req.Longitude,
            ContactName = req.ContactName.Trim(),
            ContactPhone = req.ContactPhone.Trim(),
            Note = string.IsNullOrWhiteSpace(req.Note) ? null : req.Note.Trim(),
            PaymentMethod = req.PaymentMethod!.Value,
            PaymentStatus = PaymentStatus.Unpaid
        };
        BookingStateMachine.Start(booking, customerId, now);

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync(ct); // don + dong lich su dau tien trong cung transaction
        return await GetAsync(customerId, booking.Id, ct);
    }

    // Dich vu khong ton tai -> 404; dang tat hoac danh muc tat -> 409 SERVICE_NOT_AVAILABLE (BK-4)
    private async Task<Service> LoadBookableServiceAsync(int serviceId, CancellationToken ct)
    {
        var service = await _db.Services.AsNoTracking().Include(s => s.Category)
            .FirstOrDefaultAsync(s => s.Id == serviceId, ct)
            ?? throw AppException.NotFound("Không tìm thấy dịch vụ.");
        if (!service.IsActive || !service.Category.IsActive)
            throw AppException.Conflict("SERVICE_NOT_AVAILABLE", "Dịch vụ hiện không khả dụng.");
        return service;
    }

    private async Task EnsureUnderPendingLimitAsync(int customerId, CancellationToken ct)
    {
        var pending = await _db.Bookings.CountAsync(b => b.CustomerId == customerId && b.Status == BookingStatus.Pending, ct);
        if (pending >= _options.MaxPendingBookingsPerCustomer)
            throw AppException.Conflict("BOOKING_LIMIT_REACHED",
                $"Bạn đang có {pending} đơn chờ nhân viên nhận. Vui lòng chờ hoặc huỷ bớt trước khi đặt thêm.");
    }

    private async Task<string> NewUniqueCodeAsync(DateTime now, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var code = BookingRules.NewBookingCode(now, _options);
            if (!await _db.Bookings.AnyAsync(b => b.BookingCode == code, ct)) return code;
        }
        throw new InvalidOperationException("Khong sinh duoc ma don duy nhat.");
    }

    // ================= Xem don (BK-02) =================

    public Task<PagedResult<BookingListItem>> ListAsync(int customerId, CustomerBookingQuery query, CancellationToken ct)
    {
        var q = _db.Bookings.AsNoTracking().Where(b => b.CustomerId == customerId);
        if (query.Status is { } status)
            q = q.Where(b => b.Status == status);

        return q.OrderByDescending(b => b.CreatedAt).ThenByDescending(b => b.Id)
            .Select(b => new BookingListItem
            {
                Id = b.Id,
                BookingCode = b.BookingCode,
                ServiceId = b.ServiceId,
                ServiceName = b.ServiceName,
                Status = b.Status,
                ScheduledStart = b.ScheduledStart,
                ScheduledEnd = b.ScheduledEnd,
                DistrictName = b.District.Name,
                PricingType = b.PricingType,
                Quantity = b.Quantity,
                TotalPrice = b.TotalPrice,
                PaymentMethod = b.PaymentMethod,
                PaymentStatus = b.PaymentStatus,
                WorkerName = (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress
                              || b.Status == BookingStatus.Completed) && b.Worker != null
                    ? b.Worker.User.FullName : null,
                CreatedAt = b.CreatedAt
            })
            .ToPagedAsync(query, ct);
    }

    /// <summary>Don cua nguoi khac -> 404, khong tiet lo don co ton tai (BK-6).</summary>
    public async Task<BookingDetailDto> GetAsync(int customerId, int bookingId, CancellationToken ct)
    {
        var b = await _db.Bookings.AsNoTracking()
            .Include(x => x.District)
            .Include(x => x.Worker!).ThenInclude(w => w.User)
            .FirstOrDefaultAsync(x => x.Id == bookingId && x.CustomerId == customerId, ct)
            ?? throw NotFound();

        var showWorker = b.Worker is not null && WorkerVisibleStatuses.Contains(b.Status);
        var now = Now;
        var review = await _db.Reviews.AsNoTracking().Where(r => r.BookingId == b.Id)
            .Select(r => new ReviewDto
            {
                Id = r.Id, Rating = r.Rating, Comment = r.Comment, IsVisible = r.IsVisible, CreatedAt = r.CreatedAt
            })
            .FirstOrDefaultAsync(ct);
        DateTime? reviewDeadline = b.Status == BookingStatus.Completed && b.CompletedAt is { } completedAt
            ? BookingRules.ReviewDeadline(completedAt, _options)
            : null;
        return new BookingDetailDto
        {
            Id = b.Id,
            BookingCode = b.BookingCode,
            ServiceId = b.ServiceId,
            ServiceName = b.ServiceName,
            Status = b.Status,
            ScheduledStart = b.ScheduledStart,
            ScheduledEnd = b.ScheduledEnd,
            DistrictId = b.DistrictId,
            DistrictName = b.District.Name,
            PricingType = b.PricingType,
            Quantity = b.Quantity,
            UnitPrice = b.UnitPrice,
            TotalPrice = b.TotalPrice,
            PaymentMethod = b.PaymentMethod,
            PaymentStatus = b.PaymentStatus,
            WorkerName = showWorker ? b.Worker!.User.FullName : null,
            CreatedAt = b.CreatedAt,
            AddressDetail = b.AddressDetail,
            Latitude = b.Latitude,
            Longitude = b.Longitude,
            ContactName = b.ContactName,
            ContactPhone = b.ContactPhone,
            Note = b.Note,
            ExpiresAt = b.ExpiresAt,
            AcceptedAt = b.AcceptedAt,
            CompletedAt = b.CompletedAt,
            PaidAt = b.PaidAt,
            CancelReason = b.CancelReason,
            CancelledBy = b.CancelledBy,
            Worker = showWorker
                ? new WorkerContactDto
                {
                    FullName = b.Worker!.User.FullName,
                    Phone = b.Worker.User.Phone,
                    AvgRating = b.Worker.AvgRating,
                    ReviewCount = b.Worker.ReviewCount,
                    CompletedCount = b.Worker.CompletedCount
                }
                : null,
            TransferBankInfo = showWorker && b.PaymentMethod == PaymentMethod.BankTransfer && b.PaymentStatus == PaymentStatus.Unpaid
                ? _wallet.PlatformBankInfo
                : null,
            CanCancel = BookingRules.CustomerCanCancel(b.Status, b.ScheduledStart, now, _options),
            CancelDeadline = DateTime.SpecifyKind(b.ScheduledStart.AddHours(-_options.CancelCutoffHours), DateTimeKind.Utc),
            Review = review,
            ReviewDeadline = reviewDeadline,
            CanReview = review is null && b.WorkerId is not null && reviewDeadline is { } deadline && now <= deadline,
            History = await LoadHistoryAsync(b.Id, ct)
        };
    }

    public async Task<List<BookingHistoryDto>> GetHistoryAsync(int customerId, int bookingId, CancellationToken ct)
    {
        if (!await _db.Bookings.AnyAsync(b => b.Id == bookingId && b.CustomerId == customerId, ct))
            throw NotFound();
        return await LoadHistoryAsync(bookingId, ct);
    }

    private Task<List<BookingHistoryDto>> LoadHistoryAsync(int bookingId, CancellationToken ct) =>
        BookingQueries.LoadHistoryAsync(_db, bookingId, ct);

    // ================= Huy don (BK-03, D42) =================

    public async Task<BookingDetailDto> CancelAsync(int customerId, int bookingId, string? reason, CancellationToken ct)
    {
        var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customerId, ct)
            ?? throw NotFound();
        var now = Now;

        if (booking.Status is not (BookingStatus.Pending or BookingStatus.Confirmed))
            throw BookingStateMachine.InvalidTransition();
        if (!BookingRules.CustomerCanCancel(booking.Status, booking.ScheduledStart, now, _options))
            throw AppException.Conflict("BOOKING_CANCEL_TOO_LATE", booking.Status == BookingStatus.Confirmed
                ? $"Chỉ được huỷ đơn đã có nhân viên nhận trước giờ hẹn ít nhất {_options.CancelCutoffHours} giờ. Vui lòng liên hệ nhân viên hoặc quản trị viên."
                : "Đã quá giờ hẹn, không thể huỷ đơn.");

        var note = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        BookingStateMachine.Transition(booking, BookingStatus.Cancelled, customerId, note ?? "Khách huỷ đơn", now);
        booking.CancelledBy = CancelledBy.Customer;
        booking.CancelReason = note;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Nhan vien vua nhan / he thong vua doi trang thai dung luc khach bam huy
            throw BookingStateMachine.InvalidTransition("Đơn vừa thay đổi trạng thái. Vui lòng tải lại trang rồi thử lại.");
        }
        return await GetAsync(customerId, bookingId, ct);
    }

    private static AppException NotFound() => AppException.NotFound("Không tìm thấy đơn.");
}
