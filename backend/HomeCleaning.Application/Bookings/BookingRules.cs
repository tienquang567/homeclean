using System.Globalization;
using System.Security.Cryptography;
using HomeCleaning.Application.Common;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;

namespace HomeCleaning.Application.Bookings;

/// <summary>Ket qua tinh gia + lich cho mot don (dung chung cho quote va tao don).</summary>
public record BookingCalculation(
    decimal Quantity, decimal UnitPrice, decimal TotalPrice, int TotalMinutes,
    DateTime StartUtc, DateTime EndUtc, DateTime ExpiresAtUtc);

/// <summary>Quy tac dat don thuan tuy (khong DB) theo D01, D02, D19, D40, D42 -> de unit test.</summary>
public static class BookingRules
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    /// <summary>Kiem tra so luong + gio, tinh gia va han cho nhan. Sai -> AppException voi ma loi D40.</summary>
    public static BookingCalculation Calculate(Service service, decimal? requestedQuantity, DateTimeOffset requestedStart,
        DateTime nowUtc, BookingOptions options)
    {
        var quantity = NormalizeQuantity(service, requestedQuantity);
        var totalMinutes = (int)Math.Ceiling(service.DurationMinutes * quantity);
        var (start, end) = CheckSchedule(requestedStart, totalMinutes, nowUtc, options);

        // Tien VND la so nguyen (D37); PerHour 0,5 gio x gia nguyen van co the le 0,5 dong -> lam tron
        var total = Math.Round(service.Price * quantity, 0, MidpointRounding.AwayFromZero);
        return new BookingCalculation(quantity, service.Price, total, totalMinutes, start, end,
            ExpiresAt(nowUtc, start, options));
    }

    /// <summary>D40: Fixed = 1; PerHour boi so 0,5; PerSqm so nguyen; trong [Min, Max].</summary>
    public static decimal NormalizeQuantity(Service service, decimal? requested)
    {
        if (service.PricingType == PricingType.Fixed)
        {
            if (requested is null or 1m) return 1m;
            throw QuantityInvalid("Dịch vụ trọn gói chỉ đặt số lượng 1.");
        }

        if (requested is not { } q)
            throw QuantityInvalid("Vui lòng nhập số lượng.");

        if (service.PricingType == PricingType.PerHour && q * 2 != decimal.Truncate(q * 2))
            throw QuantityInvalid("Số giờ phải là bội số của 0,5 (ví dụ 2 hoặc 2,5).");
        if (service.PricingType == PricingType.PerSqm && q != decimal.Truncate(q))
            throw QuantityInvalid("Diện tích phải là số nguyên (m²).");

        var unit = service.PricingType == PricingType.PerHour ? "giờ" : "m²";
        if (q < (service.MinQuantity ?? 0) || q > (service.MaxQuantity ?? decimal.MaxValue) || q <= 0)
            throw QuantityInvalid($"Số lượng phải từ {Format(service.MinQuantity)} đến {Format(service.MaxQuantity)} {unit}.");

        return q;
    }

    /// <summary>D40: moc 30 phut; >= now + 3h; <= now + 30 ngay; 06:00 <= gio VN bat dau; ket thuc <= 21:00 cung ngay.</summary>
    public static (DateTime StartUtc, DateTime EndUtc) CheckSchedule(DateTimeOffset requestedStart, int totalMinutes,
        DateTime nowUtc, BookingOptions o)
    {
        var startUtc = requestedStart.UtcDateTime;
        var local = startUtc + o.Offset;

        if (local.Second != 0 || local.Millisecond != 0 || local.Minute % o.SlotMinutes != 0)
            throw TimeInvalid($"Giờ bắt đầu phải theo mốc {o.SlotMinutes} phút (ví dụ 08:00, 08:30).");
        if (startUtc < nowUtc.AddHours(o.MinLeadTimeHours))
            throw TimeInvalid($"Vui lòng đặt trước ít nhất {o.MinLeadTimeHours} giờ.");
        if (startUtc > nowUtc.AddDays(o.MaxAdvanceDays))
            throw TimeInvalid($"Chỉ được đặt trước tối đa {o.MaxAdvanceDays} ngày.");
        if (local.TimeOfDay < o.DayStart)
            throw TimeInvalid($"Giờ làm việc từ {o.WorkHourStart} đến {o.WorkHourEnd}.");

        var localEnd = local.AddMinutes(totalMinutes);
        if (localEnd.Date != local.Date || localEnd.TimeOfDay > o.DayEnd)
            throw TimeInvalid($"Công việc phải xong trước {o.WorkHourEnd}. Hãy chọn giờ sớm hơn hoặc giảm số lượng.");

        return (DateTime.SpecifyKind(startUtc, DateTimeKind.Utc), DateTime.SpecifyKind(startUtc.AddMinutes(totalMinutes), DateTimeKind.Utc));
    }

    /// <summary>D19: min(now + 24h, gio hen - 1h).</summary>
    public static DateTime ExpiresAt(DateTime nowUtc, DateTime startUtc, BookingOptions o)
    {
        var byResponse = nowUtc.AddHours(o.PendingResponseHours);
        var beforeStart = startUtc.AddHours(-1);
        return DateTime.SpecifyKind(byResponse < beforeStart ? byResponse : beforeStart, DateTimeKind.Utc);
    }

    /// <summary>D42: Pending -> truoc gio hen; Confirmed -> con >= 4h. Trang thai khac -> khong.</summary>
    public static bool CustomerCanCancel(BookingStatus status, DateTime scheduledStartUtc, DateTime nowUtc, BookingOptions o) =>
        status switch
        {
            BookingStatus.Pending => nowUtc < scheduledStartUtc,
            BookingStatus.Confirmed => nowUtc <= scheduledStartUtc.AddHours(-o.CancelCutoffHours),
            _ => false
        };

    /// <summary>D46: nhan vien bo nhan duoc khi don Confirmed va con >= 4h truoc gio hen (cung moc voi khach huy).</summary>
    public static bool WorkerCanRelease(BookingStatus status, DateTime scheduledStartUtc, DateTime nowUtc, BookingOptions o) =>
        status == BookingStatus.Confirmed && nowUtc <= ReleaseDeadline(scheduledStartUtc, o);

    public static DateTime ReleaseDeadline(DateTime scheduledStartUtc, BookingOptions o) =>
        DateTime.SpecifyKind(scheduledStartUtc.AddHours(-o.CancelCutoffHours), DateTimeKind.Utc);

    /// <summary>D48: han cuoi khach danh gia = CompletedAt + 14 ngay.</summary>
    public static DateTime ReviewDeadline(DateTime completedAtUtc, BookingOptions o) =>
        DateTime.SpecifyKind(completedAtUtc.AddDays(o.ReviewWindowDays), DateTimeKind.Utc);

    /// <summary>D32: hai viec trung lich neu khoang [start, end] cua chung (cong them dem di chuyen) chong len nhau.</summary>
    public static bool Overlaps(DateTime aStart, DateTime aEnd, DateTime bStart, DateTime bEnd, BookingOptions o) =>
        aStart < bEnd.AddMinutes(o.TravelBufferMinutes) && bStart < aEnd.AddMinutes(o.TravelBufferMinutes);

    /// <summary>D45: thoi diem som nhat nhan vien duoc bam "Bat dau".</summary>
    public static DateTime StartAvailableAt(DateTime scheduledStartUtc, BookingOptions o) =>
        DateTime.SpecifyKind(scheduledStartUtc.AddMinutes(-o.StartEarlyMinutes), DateTimeKind.Utc);

    // Bo ky tu de nham (0/O, 1/I)
    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    /// <summary>D40: HC + yyMMdd (gio VN) + "-" + 4 ky tu ngau nhien, vi du HC261214-7KQ2.</summary>
    public static string NewBookingCode(DateTime nowUtc, BookingOptions o)
    {
        Span<char> random = stackalloc char[4];
        for (var i = 0; i < random.Length; i++)
            random[i] = CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)];
        return $"HC{(nowUtc + o.Offset):yyMMdd}-{new string(random)}";
    }

    private static string Format(decimal? value) => value?.ToString("0.##", Vi) ?? "?";

    private static AppException QuantityInvalid(string message) => AppException.BadRequest("BOOKING_QUANTITY_INVALID", message);
    private static AppException TimeInvalid(string message) => AppException.BadRequest("BOOKING_TIME_INVALID", message);
}
