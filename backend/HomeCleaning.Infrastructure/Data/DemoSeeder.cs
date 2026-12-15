using HomeCleaning.Application.Bookings;
using HomeCleaning.Application.Interfaces;
using HomeCleaning.Application.Wallet;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Infrastructure.Data;

/// <summary>Ket qua lenh tao du lieu demo. Created = false khi da co san va khong yeu cau lam moi.</summary>
public record DemoSeedResult(bool Created, int Users, int Services, int Bookings, int Reviews);

/// <summary>
/// Du lieu demo (D53). Moi moc thoi gian tinh tu "nowUtc" nen luc nao chay cung co viec moi con han, viec sap bat dau,
/// viec dang lam. Don duoc dung qua BookingRules + BookingStateMachine (gia lap thoi gian troi) nen dung quy tac nhu don that.
/// </summary>
public class DemoSeeder
{
    public const string EmailDomain = "@demo.local";

    private const int BaDinh = 1, HoanKiem = 2, HaiBaTrung = 3, DongDa = 4, CauGiay = 6, ThanhXuan = 7, HoangMai = 8, LongBien = 9, HaDong = 12;

    private readonly AppDbContext _db;
    private readonly IPasswordService _passwords;
    private readonly BookingOptions _options;
    private readonly DateTime _now;
    private readonly DateTime _today; // 00:00 hom nay theo gio VN (Kind = Unspecified)
    private readonly HashSet<string> _codes = [];
    private readonly List<Booking> _bookings = [];
    private readonly WalletOptions _wallet;

    public DemoSeeder(AppDbContext db, IPasswordService passwords, BookingOptions options, WalletOptions wallet, DateTime nowUtc)
    {
        _wallet = wallet;
        _db = db;
        _passwords = passwords;
        _options = options;
        _now = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);
        _today = DateTime.SpecifyKind((_now + options.Offset).Date, DateTimeKind.Unspecified);
    }

    // Vi tri gan dung cua cac dia chi demo (D57): chi de minh hoa, so nha la gia
    private static readonly Dictionary<string, (double Lat, double Lng)> Places = new()
    {
        ["Số 12 ngõ 100 Trần Thái Tông"] = (21.0330, 105.7880),
        ["Số 88 phố Duy Tân"] = (21.0310, 105.7830),
        ["Số 5 phố Đội Cấn"] = (21.0350, 105.8270),
        ["Số 21 phố Kim Mã"] = (21.0310, 105.8240),
        ["Số 48 đường Nguyễn Trãi"] = (21.0000, 105.8160),
        ["Số 15 phố Khương Trung"] = (20.9990, 105.8180),
        ["Số 7 phố Chùa Láng"] = (21.0230, 105.8050),
        ["Số 31 phố Tây Sơn"] = (21.0080, 105.8230),
        ["Số 40 phố Thái Hà"] = (21.0130, 105.8200),
        ["Số 20 phố Quang Trung"] = (20.9700, 105.7770),
        ["Số 9 phố Hàng Bông"] = (21.0295, 105.8470),
        ["Số 66 phố Bà Triệu"] = (21.0190, 105.8490),
        ["Số 3 phố Ngọc Lâm"] = (21.0440, 105.8690)
    };

    /// <param name="reset">true: xoa don cua khach demo va dua tai khoan/dich vu demo ve ban dau roi tao lai.</param>
    public async Task<DemoSeedResult> SeedAsync(string password, bool reset, CancellationToken ct = default)
    {
        var admin = await _db.Users.Where(u => u.Role == UserRole.Admin).OrderBy(u => u.Id).FirstOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("Chưa có tài khoản Admin. Hãy đặt Seed:AdminEmail và Seed:AdminPassword bằng user-secrets trước.");

        if (!reset && await _db.Users.AnyAsync(u => u.Email.EndsWith(EmailDomain), ct))
            return new DemoSeedResult(false, 0, 0, 0, 0);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        // --- Tai khoan ---
        var passwordHash = _passwords.Hash(password);
        var khach1 = await UserAsync("khach1", UserRole.Customer, "Nguyễn Minh Anh", "0900000001", "Số 12 ngõ 100 Trần Thái Tông", passwordHash, ct);
        var khach2 = await UserAsync("khach2", UserRole.Customer, "Phạm Quốc Bảo", "0900000002", "Số 5 phố Đội Cấn", passwordHash, ct);
        var khach3 = await UserAsync("khach3", UserRole.Customer, "Vũ Hải Yến", "0900000003", "Số 48 đường Nguyễn Trãi", passwordHash, ct);

        var hanh = await WorkerAsync("nhanvien1", "Nguyễn Thị Hạnh", "0900000011", 5, WorkerApprovalStatus.Approved,
            "Có 5 năm làm giúp việc gia đình theo giờ. Cẩn thận, đúng giờ, tự mang dụng cụ cơ bản.",
            [CauGiay, DongDa, BaDinh], (21.0360, 105.7900), passwordHash, ct);
        var lam = await WorkerAsync("nhanvien2", "Trần Văn Lâm", "0900000012", 3, WorkerApprovalStatus.Approved,
            "Chuyên vệ sinh máy lạnh và dọn nhà sau sửa chữa. Có đủ máy hút bụi công nghiệp, thang, bơm áp lực.",
            [CauGiay, ThanhXuan, HaDong], (21.0010, 105.8090), passwordHash, ct);
        var trang = await WorkerAsync("nhanvien3", "Lê Thu Trang", "0900000013", 2, WorkerApprovalStatus.Approved,
            "Nhận giặt sofa, nệm và dọn căn hộ. Nhanh nhẹn, gọn gàng, thân thiện.",
            [HoanKiem, HaiBaTrung, DongDa], (21.0200, 105.8400), passwordHash, ct);
        var dung = await WorkerAsync("nhanvien4", "Đỗ Văn Dũng", "0900000014", 1, WorkerApprovalStatus.Pending,
            "Từng làm tạp vụ văn phòng 1 năm, muốn nhận thêm việc dọn nhà cuối tuần.",
            [HoangMai, LongBien], null, passwordHash, ct);

        // --- Dich vu (Admin niem yet) ---
        var donNha = await ServiceAsync(1, "Dọn nhà theo giờ", "Quét, lau sàn, lau bụi, dọn bếp và nhà vệ sinh. Nhân viên mang theo dụng cụ cơ bản.",
            PricingType.PerHour, 80_000, 60, 2, 8, ct);
        var nauAn = await ServiceAsync(1, "Dọn nhà kèm nấu ăn", "Dọn dẹp nhà cửa và nấu một bữa cho gia đình từ thực phẩm có sẵn.",
            PricingType.PerHour, 100_000, 60, 2, 6, ct);
        var tongVeSinh = await ServiceAsync(2, "Tổng vệ sinh căn hộ dưới 70 m²", "Vệ sinh toàn bộ căn hộ: sàn, cửa kính, bếp, nhà vệ sinh, ban công.",
            PricingType.Fixed, 900_000, 240, null, null, ct);
        var mayLanh = await ServiceAsync(3, "Vệ sinh máy lạnh treo tường", "Vệ sinh dàn nóng, dàn lạnh, lưới lọc và kiểm tra hoạt động của một máy.",
            PricingType.Fixed, 200_000, 60, null, null, ct);
        var sofa = await ServiceAsync(4, "Giặt sofa tại nhà", "Hút bụi, giặt và hút khô một bộ sofa vải tối đa 4 chỗ ngồi.",
            PricingType.Fixed, 450_000, 120, null, null, ct);
        var nem = await ServiceAsync(4, "Giặt nệm tại nhà", "Hút bụi, giặt hai mặt và khử mùi một tấm nệm.",
            PricingType.Fixed, 350_000, 90, null, null, ct);
        var sauXayDung = await ServiceAsync(5, "Vệ sinh sau xây dựng", "Dọn bụi, vết sơn, vết xi măng sau khi xây hoặc sửa nhà. Tính theo diện tích sàn.",
            PricingType.PerSqm, 15_000, 4, 30, 120, ct);

        // Id cua khach demo phai co truoc khi xoa don cu
        await _db.SaveChangesAsync(ct);
        var affectedWorkers = await DeleteDemoBookingsAsync([khach1.Id, khach2.Id, khach3.Id], [hanh.Id, lam.Id, trang.Id, dung.Id], ct);

        // --- Don da hoan thanh + danh gia ---
        Completed(khach1, hanh, donNha, 3, CauGiay, "Số 12 ngõ 100 Trần Thái Tông", At(-12, 9), PaymentMethod.Cash,
            5, "Chị Hạnh làm rất sạch, đến đúng giờ. Lần sau mình sẽ đặt tiếp.");
        Completed(khach2, hanh, tongVeSinh, 1, BaDinh, "Số 5 phố Đội Cấn", At(-9, 8), PaymentMethod.Cash,
            4, "Nhà sạch, chỉ hơi lâu hơn dự kiến một chút.");
        Completed(khach3, lam, mayLanh, 1, ThanhXuan, "Số 48 đường Nguyễn Trãi", At(-8, 14), PaymentMethod.Cash,
            5, "Máy mát hẳn, anh thợ giải thích rõ ràng.");
        Completed(khach1, trang, sofa, 1, DongDa, "Số 7 phố Chùa Láng", At(-7, 9), PaymentMethod.BankTransfer,
            3, "Sofa sạch nhưng còn hơi ẩm khi bàn giao.");
        Completed(khach2, lam, sauXayDung, 60, HaDong, "Số 20 phố Quang Trung", At(-6, 8), PaymentMethod.BankTransfer,
            5, "Dọn kỹ, không còn vết sơn nào trên sàn.");
        Completed(khach3, hanh, donNha, 2, DongDa, "Số 31 phố Tây Sơn", At(-5, 15), PaymentMethod.Cash,
            1, "Ai cần mua đồ gia dụng giá rẻ thì nhắn tin cho mình nhé!", reviewVisible: false);
        Completed(khach3, trang, nauAn, 3, HoanKiem, "Số 9 phố Hàng Bông", At(-4, 8, 30), PaymentMethod.Cash, 5, null);
        // Chua danh gia -> khach1 danh gia truc tiep khi demo
        Completed(khach1, hanh, donNha, 2, CauGiay, "Số 12 ngõ 100 Trần Thái Tông", At(-2, 9), PaymentMethod.Cash);
        // Khach da chuyen khoan -> Admin xac nhan khi demo, vi cua nhanvien3 duoc cong 95% (D56)
        Completed(khach2, trang, nem, 1, HaiBaTrung, "Số 66 phố Bà Triệu", At(-1, 9), PaymentMethod.BankTransfer, paid: false);

        // --- Don da huy / het han ---
        var huyBoiKhach = Create(khach1, donNha, 2, DongDa, "Số 7 phố Chùa Láng", At(-3, 14), At(-5, 10));
        Cancel(huyBoiKhach, khach1.Id, CancelledBy.Customer, "Gia đình có việc đột xuất, xin hẹn dịp khác.", At(-5, 15));

        var huyBoiAdmin = Create(khach2, mayLanh, 1, ThanhXuan, "Số 15 phố Khương Trung", At(1, 9), At(-2, 9));
        Accept(huyBoiAdmin, lam, At(-2, 11));
        Cancel(huyBoiAdmin, admin.Id, CancelledBy.Admin, "Khách gọi tổng đài báo đặt nhầm dịch vụ.", At(-1, 17));

        // Long Bien: chua co nhan vien da duyet nao phuc vu -> khong ai nhan
        var hetHan = Create(khach3, sauXayDung, 40, LongBien, "Số 3 phố Ngọc Lâm", At(-2, 14), At(-3, 10));
        BookingStateMachine.Transition(hetHan, BookingStatus.Expired, null, "Hết hạn: chưa có nhân viên nhận", hetHan.ExpiresAt.AddMinutes(2));

        // --- Don dang chay ---
        // Dang lam tu it nhat 30 phut truoc
        var dangLam = Create(khach3, donNha, 2, ThanhXuan, "Số 48 đường Nguyễn Trãi", LatestSlot(_now.AddMinutes(-30), 120), At(-2, 10));
        Accept(dangLam, lam, At(-2, 12));
        BookingStateMachine.Transition(dangLam, BookingStatus.InProgress, lam.Id, "Nhân viên bắt đầu làm", dangLam.ScheduledStart);

        // Da toi luc duoc bam "Bat dau" (D45)
        var sapBatDau = Create(khach2, donNha, 2, CauGiay, "Số 88 phố Duy Tân",
            LatestSlot(_now.AddMinutes(_options.StartEarlyMinutes), 120), At(-2, 14));
        Accept(sapBatDau, hanh, At(-2, 16));

        // Con hon 4 gio -> khach huy duoc, nhan vien bo nhan duoc
        Accept(Create(khach1, sofa, 1, DongDa, "Số 7 phố Chùa Láng", At(2, 9), At(-1, 9), PaymentMethod.BankTransfer), trang, At(-1, 10));
        Accept(Create(khach3, tongVeSinh, 1, BaDinh, "Số 21 phố Kim Mã", At(2, 14), At(-1, 11)), hanh, At(-1, 13));

        // --- Viec moi, chua ai nhan. Hai don Cau Giay: nhanvien1 va nhanvien2 cung thay ---
        Create(khach1, donNha, 3, CauGiay, "Số 12 ngõ 100 Trần Thái Tông", At(1, 14), FromNow(-20),
            note: "Nhà có mèo, nhờ anh chị đóng cửa cẩn thận.");
        Create(khach2, nauAn, 2, DongDa, "Số 40 phố Thái Hà", At(3, 16), FromNow(-45));
        Create(khach3, mayLanh, 1, ThanhXuan, "Số 48 đường Nguyễn Trãi", At(3, 8), FromNow(-90), PaymentMethod.BankTransfer);

        // Nhan vien nhan roi bo nhan -> don quay lai hang cho
        var boNhan = Create(khach2, donNha, 4, CauGiay, "Số 88 phố Duy Tân", At(4, 8), At(-1, 9));
        Accept(boNhan, hanh, At(-1, 10));
        Release(boNhan, hanh, "Trùng lịch gia đình", FromNow(-60));

        _db.Bookings.AddRange(_bookings);

        // --- Vi (D56): mot yeu cau da duyet, hai yeu cau dang cho de Admin duyet khi demo ---
        var daRut = Request(lam, WalletRequestType.Withdrawal, 500_000, At(-4, 9));
        daRut.Status = WalletRequestStatus.Approved;
        daRut.ProcessedAt = At(-4, 15);
        daRut.ProcessedByUserId = admin.Id;
        _db.WalletTransactions.Add(WalletRules.FromRequest(daRut, At(-4, 15)));
        Request(trang, WalletRequestType.Withdrawal, 200_000, FromNow(-120));
        Request(hanh, WalletRequestType.Deposit, 100_000, FromNow(-60));
        await _db.SaveChangesAsync(ct);

        foreach (var workerId in affectedWorkers.Union(_bookings.Where(b => b.WorkerId != null).Select(b => b.WorkerId!.Value)))
            await RecalculateWorkerAsync(workerId, ct);
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new DemoSeedResult(true, 7, 7, _bookings.Count, _bookings.Count(b => b.Review != null));
    }

    // ---------- Tai khoan, dich vu: chua co thi tao, co roi thi dua ve nhu ban dau ----------

    private async Task<User> UserAsync(string name, UserRole role, string fullName, string phone, string? address,
        string passwordHash, CancellationToken ct)
    {
        var email = name + EmailDomain;
        var user = await _db.Users.Include(u => u.WorkerProfile!).ThenInclude(w => w.Areas).FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is null)
        {
            user = new User { Role = role, Email = email, CreatedAt = _now.AddDays(-40) };
            _db.Users.Add(user);
        }
        else if (user.Role != role)
        {
            throw new InvalidOperationException($"Email {email} đang được dùng cho vai trò khác, không thể tạo dữ liệu demo.");
        }

        user.FullName = fullName;
        user.Phone = phone;
        user.Address = address;
        user.PasswordHash = passwordHash;
        user.IsActive = true;
        user.UpdatedAt = _now;
        return user;
    }

    private async Task<User> WorkerAsync(string name, string fullName, string phone, int years, WorkerApprovalStatus status,
        string introduction, int[] districtIds, (double Lat, double Lng)? home, string passwordHash, CancellationToken ct)
    {
        var user = await UserAsync(name, UserRole.Worker, fullName, phone, null, passwordHash, ct);
        var profile = user.WorkerProfile ??= new WorkerProfile { CreatedAt = user.CreatedAt };
        profile.Introduction = introduction;
        profile.ExperienceYears = years;
        profile.BankInfo = $"Ngân hàng Demo - STK {phone} - {fullName}";
        profile.BaseLatitude = home?.Lat;
        profile.BaseLongitude = home?.Lng;
        profile.ApprovalStatus = status;
        profile.AdminNote = null;
        profile.ApprovedAt = status == WorkerApprovalStatus.Approved ? user.CreatedAt.AddDays(1) : null;
        profile.UpdatedAt = _now;

        foreach (var area in profile.Areas.Where(a => !districtIds.Contains(a.DistrictId)).ToList())
            profile.Areas.Remove(area);
        foreach (var id in districtIds.Where(id => profile.Areas.All(a => a.DistrictId != id)))
            profile.Areas.Add(new WorkerArea { DistrictId = id });
        return user;
    }

    private async Task<Service> ServiceAsync(int categoryId, string name, string description, PricingType pricing, decimal price,
        int minutes, decimal? min, decimal? max, CancellationToken ct)
    {
        var service = await _db.Services.OrderBy(s => s.Id).FirstOrDefaultAsync(s => s.Name == name, ct);
        if (service is null)
        {
            service = new Service { Name = name, CreatedAt = _now.AddDays(-40) };
            _db.Services.Add(service);
        }

        // Giu ImageUrl: anh Admin da tai len thi khong mat khi lam moi
        service.CategoryId = categoryId;
        service.Description = description;
        service.PricingType = pricing;
        service.Price = price;
        service.DurationMinutes = minutes;
        service.MinQuantity = min;
        service.MaxQuantity = max;
        service.IsActive = true;
        service.UpdatedAt = _now;
        return service;
    }

    /// <summary>Chi xoa don cua khach demo. Tra ve cac nhan vien co don bi xoa de tinh lai so lieu.</summary>
    private async Task<List<int>> DeleteDemoBookingsAsync(int[] customerIds, int[] demoWorkerIds, CancellationToken ct)
    {
        var old = _db.Bookings.Where(b => customerIds.Contains(b.CustomerId));
        var workers = await old.Where(b => b.WorkerId != null).Select(b => b.WorkerId!.Value)
            .Union(_db.BookingStatusHistories
                .Where(h => customerIds.Contains(h.Booking.CustomerId) && h.ChangedByUser!.Role == UserRole.Worker)
                .Select(h => h.ChangedByUserId!.Value))
            .ToListAsync(ct);

        // Vi (D56): giao dich cua cac don bi xoa + moi yeu cau nap/rut cua nhan vien demo
        await _db.WalletTransactions.Where(t => customerIds.Contains(t.Booking!.CustomerId)
            || demoWorkerIds.Contains(t.Request!.WorkerId)).ExecuteDeleteAsync(ct);
        await _db.WalletRequests.Where(r => demoWorkerIds.Contains(r.WorkerId)).ExecuteDeleteAsync(ct);
        await _db.Reviews.Where(r => customerIds.Contains(r.Booking.CustomerId)).ExecuteDeleteAsync(ct);
        await _db.BookingStatusHistories.Where(h => customerIds.Contains(h.Booking.CustomerId)).ExecuteDeleteAsync(ct);
        await old.ExecuteDeleteAsync(ct);
        return workers;
    }

    private async Task RecalculateWorkerAsync(int workerId, CancellationToken ct)
    {
        var profile = await _db.WorkerProfiles.SingleAsync(w => w.UserId == workerId, ct);
        profile.CompletedCount = await _db.Bookings.CountAsync(b => b.WorkerId == workerId && b.Status == BookingStatus.Completed, ct);
        profile.CancelledByWorkerCount = await _db.BookingStatusHistories.CountAsync(h => h.ChangedByUserId == workerId
            && h.OldStatus == BookingStatus.Confirmed && h.NewStatus == BookingStatus.Pending, ct);

        var ratings = await _db.Reviews.Where(r => r.IsVisible && r.Booking.WorkerId == workerId).Select(r => r.Rating).ToListAsync(ct);
        profile.ReviewCount = ratings.Count;
        profile.AvgRating = ratings.Count == 0 ? 0 : Math.Round((decimal)ratings.Sum() / ratings.Count, 2, MidpointRounding.AwayFromZero);
    }

    // ---------- Dung don theo dung quy tac, tai moc thoi gian "at" ----------

    private Booking Create(User customer, Service service, decimal quantity, int districtId, string address, DateTime startUtc,
        DateTime at, PaymentMethod payment = PaymentMethod.Cash, string? note = null)
    {
        // Calculate nem loi neu gio hen / so luong sai quy tac -> du lieu demo khong the sai lech voi don that
        var calc = BookingRules.Calculate(service, quantity, new DateTimeOffset(startUtc), at, _options);
        string code;
        do code = BookingRules.NewBookingCode(at, _options); while (!_codes.Add(code));

        var booking = new Booking
        {
            BookingCode = code,
            CustomerId = customer.Id,
            ServiceId = service.Id,
            ServiceName = service.Name,
            PricingType = service.PricingType,
            UnitPrice = calc.UnitPrice,
            Quantity = calc.Quantity,
            TotalPrice = calc.TotalPrice,
            ScheduledStart = calc.StartUtc,
            ScheduledEnd = calc.EndUtc,
            ExpiresAt = calc.ExpiresAtUtc,
            DistrictId = districtId,
            AddressDetail = address,
            Latitude = Places[address].Lat,
            Longitude = Places[address].Lng,
            ContactName = customer.FullName,
            ContactPhone = customer.Phone,
            Note = note,
            PaymentMethod = payment
        };
        BookingStateMachine.Start(booking, customer.Id, at);
        _bookings.Add(booking);
        return booking;
    }

    private static void Accept(Booking booking, User worker, DateTime at)
    {
        BookingStateMachine.Transition(booking, BookingStatus.Confirmed, worker.Id, "Nhân viên nhận việc", at);
        booking.WorkerId = worker.Id;
        booking.AcceptedAt = at;
    }

    private void Release(Booking booking, User worker, string reason, DateTime at)
    {
        BookingStateMachine.Transition(booking, BookingStatus.Pending, worker.Id, reason, at);
        booking.WorkerId = null;
        booking.AcceptedAt = null;
        booking.ExpiresAt = BookingRules.ExpiresAt(at, booking.ScheduledStart, _options);
    }

    private static void Cancel(Booking booking, int actorId, CancelledBy by, string reason, DateTime at)
    {
        BookingStateMachine.Transition(booking, BookingStatus.Cancelled, actorId, reason, at);
        booking.CancelledBy = by;
        booking.CancelReason = reason;
    }

    private void Completed(User customer, User worker, Service service, decimal quantity, int districtId, string address,
        DateTime startUtc, PaymentMethod payment, int? rating = null, string? comment = null, bool paid = true, bool reviewVisible = true)
    {
        var created = startUtc.AddDays(-1);
        var booking = Create(customer, service, quantity, districtId, address, startUtc, created, payment);
        Accept(booking, worker, created.AddMinutes(25));
        BookingStateMachine.Transition(booking, BookingStatus.InProgress, worker.Id, "Nhân viên bắt đầu làm", startUtc);

        var done = booking.ScheduledEnd;
        BookingStateMachine.Transition(booking, BookingStatus.Completed, worker.Id, "Nhân viên hoàn thành", done);
        booking.CompletedAt = done;
        // Tien mat: tru hoa hong luc hoan thanh. Chuyen khoan: cong vi luc Admin xac nhan (D56)
        if (payment == PaymentMethod.Cash) _db.WalletTransactions.Add(WalletRules.Settle(booking, _wallet.CommissionRate, done));
        else if (paid) _db.WalletTransactions.Add(WalletRules.Settle(booking, _wallet.CommissionRate, done.AddMinutes(10)));
        if (paid)
        {
            booking.PaymentStatus = PaymentStatus.Paid;
            booking.PaidAt = booking.UpdatedAt = done.AddMinutes(10);
        }
        if (rating is { } stars)
        {
            var at = done.AddHours(2);
            booking.Review = new Review { Rating = stars, Comment = comment, IsVisible = reviewVisible, CreatedAt = at, UpdatedAt = at };
        }
    }

    private WalletRequest Request(User worker, WalletRequestType type, decimal amount, DateTime at)
    {
        var request = new WalletRequest
        {
            WorkerId = worker.Id, Type = type, Amount = amount, CreatedAt = at,
            BankInfo = type == WalletRequestType.Withdrawal ? worker.WorkerProfile!.BankInfo : null
        };
        _db.WalletRequests.Add(request);
        return request;
    }

    // ---------- Thoi gian ----------

    /// <summary>Gio VN cua ngay cach hom nay "day" ngay, doi sang UTC.</summary>
    private DateTime At(int day, int hour, int minute = 0) => ToUtc(_today.AddDays(day).AddHours(hour).AddMinutes(minute));

    private DateTime FromNow(int minutes) => _now.AddMinutes(minutes);

    private DateTime ToUtc(DateTime local) => DateTime.SpecifyKind(local - _options.Offset, DateTimeKind.Utc);

    /// <summary>Moc 30 phut muon nhat khong qua "limitUtc" ma viec dai "minutes" phut van nam trong gio lam viec (D40).</summary>
    private DateTime LatestSlot(DateTime limitUtc, int minutes)
    {
        var local = DateTime.SpecifyKind(limitUtc + _options.Offset, DateTimeKind.Unspecified);
        var slot = TimeSpan.FromMinutes(_options.SlotMinutes);
        var time = TimeSpan.FromTicks(local.TimeOfDay.Ticks / slot.Ticks * slot.Ticks);
        var last = _options.DayEnd - TimeSpan.FromMinutes(minutes);

        if (time < _options.DayStart) return ToUtc(local.Date.AddDays(-1) + last); // sang som -> viec cuoi ngay hom truoc
        return ToUtc(local.Date + (time < last ? time : last));
    }
}
