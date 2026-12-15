using System.Globalization;

namespace HomeCleaning.Application.Bookings;

/// <summary>Tham so dat don (DECISIONS muc 3), doc tu appsettings muc "Booking".</summary>
public class BookingOptions
{
    public int MinLeadTimeHours { get; set; } = 3;
    public int MaxAdvanceDays { get; set; } = 30;
    public string WorkHourStart { get; set; } = "06:00";
    public string WorkHourEnd { get; set; } = "21:00";
    public int SlotMinutes { get; set; } = 30;
    public int CancelCutoffHours { get; set; } = 4;
    public int PendingResponseHours { get; set; } = 24;
    public int MaxPendingBookingsPerCustomer { get; set; } = 5;

    /// <summary>Nhan vien duoc bat dau som nhat bao nhieu phut truoc gio hen (D45).</summary>
    public int StartEarlyMinutes { get; set; } = 30;

    /// <summary>Khoang dem di chuyen giua 2 viec cua cung nhan vien khi kiem tra trung lich (D32, D43).</summary>
    public int TravelBufferMinutes { get; set; } = 30;

    /// <summary>Khach danh gia duoc trong bao nhieu ngay sau khi hoan thanh (D48).</summary>
    public int ReviewWindowDays { get; set; } = 14;

    /// <summary>Chu ky job nen chuyen don Pending qua han -> Expired (D47).</summary>
    public int ExpiryJobMinutes { get; set; } = 5;

    /// <summary>Ban kinh dem nhan vien "gan nha" hien cho khach (D57).</summary>
    public double NearbyRadiusKm { get; set; } = 5;

    /// <summary>Gio Viet Nam = UTC+7, khong co gio mua he nen dung do lech co dinh.</summary>
    public int TimeZoneOffsetHours { get; set; } = 7;

    public TimeSpan Offset => TimeSpan.FromHours(TimeZoneOffsetHours);
    public TimeSpan DayStart => TimeSpan.ParseExact(WorkHourStart, @"hh\:mm", CultureInfo.InvariantCulture);
    public TimeSpan DayEnd => TimeSpan.ParseExact(WorkHourEnd, @"hh\:mm", CultureInfo.InvariantCulture);
}
