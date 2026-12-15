using HomeCleaning.Application.Bookings;
using HomeCleaning.Application.Common;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;

namespace HomeCleaning.Tests.Bookings;

/// <summary>Test don vi cho quy tac dat lich (D40, D42, D19) va may trang thai don. Khong dung DB.</summary>
public class BookingRulesTests
{
    private static readonly BookingOptions O = new();
    private static readonly TimeSpan Vn = TimeSpan.FromHours(7);

    // "Bay gio" co dinh: 14/12/2026 07:00 gio VN (= 00:00 UTC)
    private static readonly DateTime Now = new(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc);

    private static DateTimeOffset VnTime(int day, int hour, int minute = 0) => new(2026, 12, day, hour, minute, 0, Vn);

    private static Service Fixed(decimal price = 300_000, int minutes = 120) =>
        new() { PricingType = PricingType.Fixed, Price = price, DurationMinutes = minutes };

    private static Service PerHour(decimal price = 100_000, decimal min = 2, decimal max = 8) =>
        new() { PricingType = PricingType.PerHour, Price = price, DurationMinutes = 60, MinQuantity = min, MaxQuantity = max };

    private static Service PerSqm() =>
        new() { PricingType = PricingType.PerSqm, Price = 15_000, DurationMinutes = 2, MinQuantity = 20, MaxQuantity = 300 };

    private static string CodeOf(Action action) => Assert.Throws<AppException>(action).Code;

    // ---------- So luong ----------
    [Theory]
    [InlineData(null)]
    [InlineData(1.0)]
    public void Fixed_Quantity_IsAlwaysOne(double? qty) =>
        Assert.Equal(1m, BookingRules.NormalizeQuantity(Fixed(), (decimal?)qty));

    [Fact]
    public void Fixed_QuantityNotOne_IsInvalid() =>
        Assert.Equal("BOOKING_QUANTITY_INVALID", CodeOf(() => BookingRules.NormalizeQuantity(Fixed(), 2)));

    [Theory]
    [InlineData(2.3)]   // khong phai boi so 0,5
    [InlineData(1.5)]   // duoi Min = 2
    [InlineData(8.5)]   // tren Max = 8
    public void PerHour_BadQuantity_IsInvalid(double qty) =>
        Assert.Equal("BOOKING_QUANTITY_INVALID", CodeOf(() => BookingRules.NormalizeQuantity(PerHour(), (decimal)qty)));

    [Fact]
    public void PerHour_MissingQuantity_IsInvalid() =>
        Assert.Equal("BOOKING_QUANTITY_INVALID", CodeOf(() => BookingRules.NormalizeQuantity(PerHour(), null)));

    [Fact]
    public void PerSqm_Fraction_IsInvalid() =>
        Assert.Equal("BOOKING_QUANTITY_INVALID", CodeOf(() => BookingRules.NormalizeQuantity(PerSqm(), 50.5m)));

    [Fact]
    public void Quantity_OutOfRange_Message_ShowsLimits()
    {
        var ex = Assert.Throws<AppException>(() => BookingRules.NormalizeQuantity(PerHour(), 10));
        Assert.Equal("Số lượng phải từ 2 đến 8 giờ.", ex.Message);
    }

    // ---------- Gia + thoi luong ----------
    [Fact]
    public void Calculate_PerHour_PriceAndDuration()
    {
        var calc = BookingRules.Calculate(PerHour(), 2.5m, VnTime(16, 9), Now, O);

        Assert.Equal(250_000m, calc.TotalPrice);
        Assert.Equal(150, calc.TotalMinutes);
        Assert.Equal(new DateTime(2026, 12, 16, 2, 0, 0, DateTimeKind.Utc), calc.StartUtc);
        Assert.Equal(new DateTime(2026, 12, 16, 4, 30, 0, DateTimeKind.Utc), calc.EndUtc);
        Assert.Equal(DateTimeKind.Utc, calc.StartUtc.Kind);
    }

    [Fact]
    public void Calculate_RoundsHalfDongAwayFromZero()
    {
        // 99.999 x 2,5 = 249.997,5 -> 249.998
        var calc = BookingRules.Calculate(PerHour(price: 99_999), 2.5m, VnTime(16, 9), Now, O);
        Assert.Equal(249_998m, calc.TotalPrice);
    }

    [Fact]
    public void Calculate_PerSqm_DurationRoundsUp()
    {
        // 2 phut/m2 x 45 m2 = 90 phut
        var calc = BookingRules.Calculate(PerSqm(), 45, VnTime(16, 9), Now, O);
        Assert.Equal(675_000m, calc.TotalPrice);
        Assert.Equal(90, calc.TotalMinutes);
    }

    // ---------- Gio dat ----------
    [Theory]
    [InlineData(15, 8, 10)]   // BK-12: khong theo moc 30 phut
    [InlineData(14, 9, 0)]    // chi truoc 2 gio (< 3 gio)
    [InlineData(14, 5, 30)]   // da qua
    [InlineData(15, 5, 30)]   // truoc 06:00
    [InlineData(15, 20, 0)]   // 20:00 + 2 gio = 22:00 > 21:00
    public void Schedule_Invalid(int day, int hour, int minute) =>
        Assert.Equal("BOOKING_TIME_INVALID",
            CodeOf(() => BookingRules.CheckSchedule(VnTime(day, hour, minute), 120, Now, O)));

    [Fact]
    public void Schedule_TooFarAhead_IsInvalid() =>
        Assert.Equal("BOOKING_TIME_INVALID",
            CodeOf(() => BookingRules.CheckSchedule(new DateTimeOffset(2027, 1, 14, 9, 0, 0, Vn), 60, Now, O)));

    [Fact]
    public void Schedule_EndingExactlyAt21_IsValid()
    {
        var (_, end) = BookingRules.CheckSchedule(VnTime(15, 19), 120, Now, O);
        Assert.Equal(new DateTime(2026, 12, 15, 14, 0, 0, DateTimeKind.Utc), end); // 21:00 VN
    }

    [Fact]
    public void Schedule_ExactlyThreeHoursAhead_IsValid() =>
        BookingRules.CheckSchedule(VnTime(14, 10), 60, Now, O);

    [Fact]
    public void Schedule_SameMomentInOtherOffset_IsAccepted()
    {
        // 02:00 UTC = 09:00 VN -> hop le du client gui kem mui gio khac
        var (start, _) = BookingRules.CheckSchedule(new DateTimeOffset(2026, 12, 16, 2, 0, 0, TimeSpan.Zero), 60, Now, O);
        Assert.Equal(new DateTime(2026, 12, 16, 2, 0, 0, DateTimeKind.Utc), start);
    }

    // ---------- Han cho nhan (D19) ----------
    [Fact]
    public void ExpiresAt_FarBooking_Is24HoursFromNow() =>
        Assert.Equal(Now.AddHours(24), BookingRules.ExpiresAt(Now, Now.AddDays(5), O));

    [Fact]
    public void ExpiresAt_SoonBooking_IsOneHourBeforeStart() =>
        Assert.Equal(Now.AddHours(4), BookingRules.ExpiresAt(Now, Now.AddHours(5), O));

    // ---------- Huy (D42) ----------
    [Theory]
    [InlineData(BookingStatus.Pending, 1, true)]
    [InlineData(BookingStatus.Pending, -1, false)]
    [InlineData(BookingStatus.Confirmed, 5, true)]
    [InlineData(BookingStatus.Confirmed, 4, true)]
    [InlineData(BookingStatus.Confirmed, 3, false)]
    [InlineData(BookingStatus.InProgress, 10, false)]
    [InlineData(BookingStatus.Completed, 10, false)]
    public void CustomerCanCancel_Rules(BookingStatus status, int hoursUntilStart, bool expected) =>
        Assert.Equal(expected, BookingRules.CustomerCanCancel(status, Now.AddHours(hoursUntilStart), Now, O));

    // ---------- Trung lich (D32) + gio bat dau (D45) ----------
    [Theory]
    [InlineData(11, 0, true)]    // sat nhau, thieu dem 30'
    [InlineData(11, 29, true)]
    [InlineData(11, 30, false)]  // vua du dem
    [InlineData(7, 0, true)]     // 07:00-09:00 ket thuc dung luc viec kia bat dau
    [InlineData(6, 30, false)]   // 06:30-08:30, cach 30'
    public void Overlaps_UsesTravelBuffer(int hour, int minute, bool expected)
    {
        // Viec A: 09:00-11:00; viec B dai 2 gio bat dau luc hour:minute
        var aStart = new DateTime(2026, 12, 20, 9, 0, 0, DateTimeKind.Utc);
        var bStart = new DateTime(2026, 12, 20, hour, minute, 0, DateTimeKind.Utc);
        Assert.Equal(expected, BookingRules.Overlaps(aStart, aStart.AddHours(2), bStart, bStart.AddHours(2), O));
        Assert.Equal(expected, BookingRules.Overlaps(bStart, bStart.AddHours(2), aStart, aStart.AddHours(2), O));
    }

    [Fact]
    public void StartAvailableAt_Is30MinutesBefore() =>
        Assert.Equal(Now.AddHours(5).AddMinutes(-30), BookingRules.StartAvailableAt(Now.AddHours(5), O));

    // ---------- Bo nhan (D46) + han danh gia (D48) ----------
    [Theory]
    [InlineData(BookingStatus.Confirmed, 240, true)]    // dung 4h truoc gio hen
    [InlineData(BookingStatus.Confirmed, 239, false)]   // thieu 1 phut
    [InlineData(BookingStatus.InProgress, 600, false)]
    [InlineData(BookingStatus.Pending, 600, false)]
    public void WorkerCanRelease_OnlyConfirmed_AtLeast4h(BookingStatus status, int minutesBeforeStart, bool expected) =>
        Assert.Equal(expected, BookingRules.WorkerCanRelease(status, Now.AddMinutes(minutesBeforeStart), Now, O));

    [Fact]
    public void ReviewDeadline_Is14DaysAfterCompleted() =>
        Assert.Equal(Now.AddDays(14), BookingRules.ReviewDeadline(Now, O));

    // ---------- Ma don ----------
    [Fact]
    public void BookingCode_Format()
    {
        var code = BookingRules.NewBookingCode(new DateTime(2026, 12, 14, 18, 0, 0, DateTimeKind.Utc), O);
        // 18:00 UTC = 01:00 ngay 15 gio VN
        Assert.Matches(@"^HC261215-[A-HJ-NP-Z2-9]{4}$", code);
    }

    // ---------- May trang thai ----------
    [Fact]
    public void StateMachine_Start_WritesFirstHistory()
    {
        var booking = new Booking();
        BookingStateMachine.Start(booking, 7, Now);

        Assert.Equal(BookingStatus.Pending, booking.Status);
        var h = Assert.Single(booking.StatusHistories);
        Assert.Null(h.OldStatus);
        Assert.Equal(BookingStatus.Pending, h.NewStatus);
        Assert.Equal(7, h.ChangedByUserId);
    }

    [Fact]
    public void StateMachine_ValidTransition_WritesHistory()
    {
        var booking = new Booking { Status = BookingStatus.Pending };
        BookingStateMachine.Transition(booking, BookingStatus.Cancelled, 7, "Bận", Now);

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        var h = Assert.Single(booking.StatusHistories);
        Assert.Equal(BookingStatus.Pending, h.OldStatus);
        Assert.Equal(BookingStatus.Cancelled, h.NewStatus);
    }

    [Theory]
    [InlineData(BookingStatus.Completed, BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.Pending)]
    [InlineData(BookingStatus.InProgress, BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Pending, BookingStatus.Completed)]
    [InlineData(BookingStatus.Expired, BookingStatus.Confirmed)]
    public void StateMachine_InvalidTransition_Throws(BookingStatus from, BookingStatus to)
    {
        var booking = new Booking { Status = from };
        Assert.Equal("BOOKING_INVALID_TRANSITION", CodeOf(() => BookingStateMachine.Transition(booking, to, 1, null, Now)));
        Assert.Equal(from, booking.Status);
        Assert.Empty(booking.StatusHistories);
    }
}
