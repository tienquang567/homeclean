using HomeCleaning.Application.Common;
using HomeCleaning.Application.Interfaces;
using HomeCleaning.Application.Wallet;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Bookings;

/// <summary>
/// Phia nhan vien cua don (WK-03, WK-04, WK-05; D43-D45): viec moi, nhan viec (ai truoc duoc truoc),
/// viec cua toi, bat dau / hoan thanh / da thu tien. Moi doi trang thai di qua BookingStateMachine.
/// </summary>
public class WorkerJobService
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _time;
    private readonly BookingOptions _options;
    private readonly WalletOptions _wallet;

    public WorkerJobService(IAppDbContext db, TimeProvider time, BookingOptions options, WalletOptions wallet)
    {
        _db = db;
        _time = time;
        _options = options;
        _wallet = wallet;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    // ================= Viec moi (WK-03, D43) =================

    public async Task<PagedResult<JobListItem>> ListJobsAsync(int workerId, JobBoardQuery query, CancellationToken ct)
    {
        await EnsureApprovedAsync(workerId, ct);
        var now = Now;
        var buffer = _options.TravelBufferMinutes;
        var myAreas = MyAreas(workerId);
        var myActive = MyActiveJobs(workerId);

        var q = _db.Bookings.AsNoTracking().Where(b =>
            b.Status == BookingStatus.Pending && b.WorkerId == null && b.ExpiresAt > now
            && myAreas.Contains(b.DistrictId)
            // Bo viec trung lich voi viec minh da nhan (D32): cung cong thuc voi BookingRules.Overlaps
            && !myActive.Any(o => o.ScheduledStart < b.ScheduledEnd.AddMinutes(buffer)
                                  && b.ScheduledStart < o.ScheduledEnd.AddMinutes(buffer)));
        if (query.DistrictId is { } districtId)
            q = q.Where(b => b.DistrictId == districtId);

        var home = await _db.WorkerProfiles.Where(w => w.UserId == workerId)
            .Select(w => new { w.BaseLatitude, w.BaseLongitude }).FirstAsync(ct);
        var sorted = q.OrderBy(b => b.ScheduledStart);
        if (query.Sort == JobSort.Distance && home is { BaseLatitude: { } lat, BaseLongitude: { } lng })
        {
            // Xep theo diem da lam mo, cung diem voi khoang cach tra ve: thu tu khong lo vi tri dung (D57)
            sorted = q.OrderBy(b => b.Latitude == null)
                .ThenBy(b => Math.Pow(Math.Round(b.Latitude!.Value / GeoRules.BlurStep) * GeoRules.BlurStep - lat, 2)
                             + Math.Pow((Math.Round(b.Longitude!.Value / GeoRules.BlurStep) * GeoRules.BlurStep - lng) * GeoRules.LongitudeScale, 2))
                .ThenBy(b => b.ScheduledStart);
        }

        var page = await sorted.ThenBy(b => b.Id)
            .Select(b => new JobListItem
            {
                Id = b.Id,
                BookingCode = b.BookingCode,
                ServiceName = b.ServiceName,
                PricingType = b.PricingType,
                Quantity = b.Quantity,
                TotalPrice = b.TotalPrice,
                PaymentMethod = b.PaymentMethod,
                ScheduledStart = b.ScheduledStart,
                ScheduledEnd = b.ScheduledEnd,
                DistrictId = b.DistrictId,
                DistrictName = b.District.Name,
                Note = b.Note,
                ApproxLatitude = b.Latitude == null ? null : Math.Round(b.Latitude.Value / GeoRules.BlurStep) * GeoRules.BlurStep,
                ApproxLongitude = b.Longitude == null ? null : Math.Round(b.Longitude.Value / GeoRules.BlurStep) * GeoRules.BlurStep,
                ExpiresAt = b.ExpiresAt
            })
            .ToPagedAsync(query, ct);
        foreach (var job in page.Items)
            job.DistanceKm = GeoRules.DistanceKm(home.BaseLatitude, home.BaseLongitude, job.ApproxLatitude, job.ApproxLongitude);
        return page;
    }

    // ================= Nhan viec (WK-04, D44) =================

    public async Task<WorkerBookingDetailDto> AcceptAsync(int workerId, int bookingId, CancellationToken ct)
    {
        await EnsureApprovedAsync(workerId, ct);
        // No qua muc -> phai nap vi truoc (D57). Viec da nhan khong bi anh huong.
        if (WalletRules.ReachedDebtLimit(await WalletService.BalanceAsync(_db, workerId, ct), _wallet.MaxDebt))
            throw AppException.Conflict("WALLET_DEBT_LIMIT",
                $"Ví của bạn đang nợ từ {CreateWalletRequest.Money(_wallet.MaxDebt)} đ nên chưa nhận được việc mới. Hãy nạp tiền vào ví.");
        var now = Now;

        // Don ngoai khu vuc cua minh -> 404, khong tiet lo don co ton tai
        var myAreas = MyAreas(workerId);
        var booking = await _db.Bookings
            .FirstOrDefaultAsync(b => b.Id == bookingId && myAreas.Contains(b.DistrictId), ct)
            ?? throw AppException.NotFound("Không tìm thấy việc.");

        if (booking.Status is BookingStatus.Confirmed or BookingStatus.InProgress or BookingStatus.Completed)
            throw AlreadyTaken(booking.WorkerId == workerId ? "Bạn đã nhận việc này rồi." : "Việc này đã có nhân viên khác nhận.");
        if (booking.Status != BookingStatus.Pending || booking.ExpiresAt <= now)
            throw BookingStateMachine.InvalidTransition("Việc này không còn nhận được (khách đã huỷ hoặc đã hết hạn).");

        var (start, end, buffer) = (booking.ScheduledStart, booking.ScheduledEnd, _options.TravelBufferMinutes);
        var conflict = await MyActiveJobs(workerId).AnyAsync(o =>
            o.ScheduledStart < end.AddMinutes(buffer) && start < o.ScheduledEnd.AddMinutes(buffer), ct);
        if (conflict)
            throw AppException.Conflict("BOOKING_SLOT_CONFLICT",
                $"Việc này trùng giờ với việc bạn đã nhận (hai việc phải cách nhau ít nhất {buffer} phút).");

        BookingStateMachine.Transition(booking, BookingStatus.Confirmed, workerId, "Nhân viên nhận việc", now);
        booking.WorkerId = workerId;
        booking.AcceptedAt = now;

        try
        {
            // RowVersion: hai nguoi cung nhan -> nguoi luu sau bi tu choi (D32, D44)
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw AlreadyTaken("Việc này vừa có nhân viên khác nhận.");
        }
        return await GetMyBookingAsync(workerId, bookingId, ct);
    }

    // ================= Viec cua toi (WK-05, D45) =================

    public Task<PagedResult<WorkerBookingListItem>> ListMyBookingsAsync(int workerId, WorkerBookingQuery query, CancellationToken ct)
    {
        var q = _db.Bookings.AsNoTracking().Where(b => b.WorkerId == workerId);
        if (query.Status is { } status)
            q = q.Where(b => b.Status == status);

        // Viec sap lam / dang lam: gan nhat truoc; con lai (lich su): moi nhat truoc
        q = query.Status is BookingStatus.Confirmed or BookingStatus.InProgress
            ? q.OrderBy(b => b.ScheduledStart).ThenBy(b => b.Id)
            : q.OrderByDescending(b => b.ScheduledStart).ThenByDescending(b => b.Id);

        return q.Select(b => new WorkerBookingListItem
            {
                Id = b.Id,
                BookingCode = b.BookingCode,
                ServiceName = b.ServiceName,
                PricingType = b.PricingType,
                Quantity = b.Quantity,
                TotalPrice = b.TotalPrice,
                Status = b.Status,
                PaymentMethod = b.PaymentMethod,
                PaymentStatus = b.PaymentStatus,
                ScheduledStart = b.ScheduledStart,
                ScheduledEnd = b.ScheduledEnd,
                DistrictName = b.District.Name,
                ContactName = b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress
                              || b.Status == BookingStatus.Completed ? b.ContactName : null
            })
            .ToPagedAsync(query, ct);
    }

    public async Task<WorkerBookingDetailDto> GetMyBookingAsync(int workerId, int bookingId, CancellationToken ct)
    {
        var b = await _db.Bookings.AsNoTracking().Include(x => x.District)
            .FirstOrDefaultAsync(x => x.Id == bookingId && x.WorkerId == workerId, ct)
            ?? throw NotFound();

        var settled = await _db.WalletTransactions.AsNoTracking().Where(t => t.BookingId == b.Id)
            .Select(t => (decimal?)t.CommissionAmount).FirstOrDefaultAsync(ct);
        var now = Now;
        var showContact = b.Status is BookingStatus.Confirmed or BookingStatus.InProgress or BookingStatus.Completed;
        var startAvailableAt = BookingRules.StartAvailableAt(b.ScheduledStart, _options);
        return new WorkerBookingDetailDto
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
            PaymentMethod = b.PaymentMethod,
            PaymentStatus = b.PaymentStatus,
            ScheduledStart = b.ScheduledStart,
            ScheduledEnd = b.ScheduledEnd,
            DistrictId = b.DistrictId,
            DistrictName = b.District.Name,
            ContactName = showContact ? b.ContactName : null,
            ContactPhone = showContact ? b.ContactPhone : null,
            AddressDetail = showContact ? b.AddressDetail : null,
            Latitude = showContact ? b.Latitude : null,
            Longitude = showContact ? b.Longitude : null,
            Note = b.Note,
            AcceptedAt = b.AcceptedAt,
            CompletedAt = b.CompletedAt,
            PaidAt = b.PaidAt,
            CancelReason = b.CancelReason,
            CancelledBy = b.CancelledBy,
            CanStart = b.Status == BookingStatus.Confirmed && now >= startAvailableAt,
            CanComplete = b.Status == BookingStatus.InProgress,
            // Chuyen khoan: tien vao tai khoan HomeClean, Admin xac nhan (D56)
            CanMarkPaid = b.Status == BookingStatus.Completed && b.PaymentStatus == PaymentStatus.Unpaid
                          && b.PaymentMethod == PaymentMethod.Cash,
            CommissionAmount = WalletRules.DisplayCommission(b, settled, _wallet.CommissionRate),
            StartAvailableAt = startAvailableAt,
            CanRelease = BookingRules.WorkerCanRelease(b.Status, b.ScheduledStart, now, _options),
            ReleaseDeadline = BookingRules.ReleaseDeadline(b.ScheduledStart, _options),
            Review = await _db.Reviews.AsNoTracking()
                .Where(r => r.BookingId == b.Id && r.IsVisible)
                .Select(r => new ReviewDto
                {
                    Id = r.Id, Rating = r.Rating, Comment = r.Comment, IsVisible = r.IsVisible, CreatedAt = r.CreatedAt
                })
                .FirstOrDefaultAsync(ct),
            History = await BookingQueries.LoadHistoryAsync(_db, b.Id, ct)
        };
    }

    /// <summary>
    /// Bo nhan (WK-06, D46): Confirmed -> Pending khi con >= 4h truoc gio hen. Don quay lai danh sach viec moi
    /// voi han cho nhan moi; tang so lan bo nhan cua nhan vien. Tat ca trong mot lan luu (RowVersion).
    /// </summary>
    public async Task ReleaseAsync(int workerId, int bookingId, string? reason, CancellationToken ct)
    {
        var booking = await LoadMyBookingAsync(workerId, bookingId, ct);
        var now = Now;
        if (booking.Status != BookingStatus.Confirmed)
            throw BookingStateMachine.InvalidTransition("Chỉ bỏ nhận được việc đã nhận và chưa bắt đầu.");
        if (!BookingRules.WorkerCanRelease(booking.Status, booking.ScheduledStart, now, _options))
            throw AppException.Conflict("BOOKING_CANCEL_TOO_LATE",
                $"Chỉ được bỏ nhận trước giờ hẹn ít nhất {_options.CancelCutoffHours} giờ. Vui lòng liên hệ quản trị viên.");

        var note = string.IsNullOrWhiteSpace(reason) ? "Nhân viên bỏ nhận" : $"Nhân viên bỏ nhận: {reason.Trim()}";
        BookingStateMachine.Transition(booking, BookingStatus.Pending, workerId, note, now);
        booking.WorkerId = null;
        booking.AcceptedAt = null;
        booking.ExpiresAt = BookingRules.ExpiresAt(now, booking.ScheduledStart, _options);

        var profile = await _db.WorkerProfiles.FirstAsync(w => w.UserId == workerId, ct);
        profile.CancelledByWorkerCount += 1;
        profile.UpdatedAt = now;

        await SaveAsync(ct);
    }

    /// <summary>Confirmed -> InProgress, som nhat 30 phut truoc gio hen (WK-8).</summary>
    public async Task<WorkerBookingDetailDto> StartAsync(int workerId, int bookingId, CancellationToken ct)
    {
        var booking = await LoadMyBookingAsync(workerId, bookingId, ct);
        var now = Now;
        if (booking.Status != BookingStatus.Confirmed)
            throw BookingStateMachine.InvalidTransition("Chỉ bắt đầu được việc đã nhận và chưa làm.");

        var availableAt = BookingRules.StartAvailableAt(booking.ScheduledStart, _options);
        if (now < availableAt)
            throw BookingStateMachine.InvalidTransition(
                $"Chưa tới giờ: chỉ được bắt đầu từ {availableAt + _options.Offset:HH:mm dd/MM/yyyy} ({_options.StartEarlyMinutes} phút trước giờ hẹn).");

        BookingStateMachine.Transition(booking, BookingStatus.InProgress, workerId, "Nhân viên bắt đầu làm", now);
        await SaveAsync(ct);
        return await GetMyBookingAsync(workerId, bookingId, ct);
    }

    /// <summary>InProgress -> Completed, cong so viec da lam va tru hoa hong don tien mat (D56) trong cung lan luu.</summary>
    public async Task<WorkerBookingDetailDto> CompleteAsync(int workerId, int bookingId, CancellationToken ct)
    {
        var booking = await LoadMyBookingAsync(workerId, bookingId, ct);
        var now = Now;
        if (booking.Status != BookingStatus.InProgress)
            throw BookingStateMachine.InvalidTransition("Chỉ hoàn thành được việc đang làm. Hãy bấm \"Bắt đầu\" trước.");

        BookingStateMachine.Transition(booking, BookingStatus.Completed, workerId, "Nhân viên hoàn thành", now);
        booking.CompletedAt = now;
        var profile = await _db.WorkerProfiles.FirstAsync(w => w.UserId == workerId, ct);
        profile.CompletedCount += 1;
        profile.UpdatedAt = now;
        if (booking.PaymentMethod == PaymentMethod.Cash)
            _db.WalletTransactions.Add(WalletRules.Settle(booking, _wallet.CommissionRate, now));

        await SaveAsync(ct);
        return await GetMyBookingAsync(workerId, bookingId, ct);
    }

    /// <summary>Danh dau da thu tien (khong doi trang thai don nen khong ghi lich su).</summary>
    public async Task<WorkerBookingDetailDto> MarkPaidAsync(int workerId, int bookingId, CancellationToken ct)
    {
        var booking = await LoadMyBookingAsync(workerId, bookingId, ct);
        if (booking.Status != BookingStatus.Completed)
            throw BookingStateMachine.InvalidTransition("Chỉ đánh dấu đã thu tiền sau khi hoàn thành việc.");
        if (booking.PaymentMethod != PaymentMethod.Cash)
            throw BookingStateMachine.InvalidTransition("Đơn này khách chuyển khoản cho HomeClean. Quản trị viên sẽ xác nhận và cộng tiền vào ví của bạn.");
        if (booking.PaymentStatus == PaymentStatus.Paid)
            throw BookingStateMachine.InvalidTransition("Đơn này đã được đánh dấu đã thu tiền.");

        var now = Now;
        booking.PaymentStatus = PaymentStatus.Paid;
        booking.PaidAt = now;
        booking.UpdatedAt = now;
        await SaveAsync(ct);
        return await GetMyBookingAsync(workerId, bookingId, ct);
    }

    // ================= Ho tro =================

    // Chi nhan vien Approved moi xem/nhan viec moi (D33). Tai khoan bi khoa da bi chan o buoc xac thuc (D13).
    private async Task EnsureApprovedAsync(int workerId, CancellationToken ct)
    {
        var status = await _db.WorkerProfiles.Where(w => w.UserId == workerId)
            .Select(w => (WorkerApprovalStatus?)w.ApprovalStatus).FirstOrDefaultAsync(ct);
        if (status != WorkerApprovalStatus.Approved)
            throw AppException.Forbidden("WORKER_NOT_APPROVED",
                status == WorkerApprovalStatus.Suspended
                    ? "Tài khoản nhân viên đang bị tạm ngưng nên không nhận được việc mới."
                    : "Hồ sơ nhân viên chưa được duyệt nên chưa nhận được việc.");
    }

    private IQueryable<int> MyAreas(int workerId) =>
        _db.WorkerAreas.Where(a => a.WorkerId == workerId).Select(a => a.DistrictId);

    private IQueryable<Booking> MyActiveJobs(int workerId) =>
        _db.Bookings.Where(o => o.WorkerId == workerId
                                && (o.Status == BookingStatus.Confirmed || o.Status == BookingStatus.InProgress));

    // Viec cua nguoi khac -> 404 (WK-7)
    private async Task<Booking> LoadMyBookingAsync(int workerId, int bookingId, CancellationToken ct) =>
        await _db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && b.WorkerId == workerId, ct)
        ?? throw NotFound();

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Khach vua huy / thao tac khac chen ngang dung luc nhan vien bam
            throw BookingStateMachine.InvalidTransition("Đơn vừa thay đổi trạng thái. Vui lòng tải lại trang rồi thử lại.");
        }
    }

    private static AppException AlreadyTaken(string message) => AppException.Conflict("BOOKING_ALREADY_TAKEN", message);
    private static AppException NotFound() => AppException.NotFound("Không tìm thấy việc.");
}
