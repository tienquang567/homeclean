using HomeCleaning.Application.Common;
using HomeCleaning.Core.Enums;

namespace HomeCleaning.Application.Bookings;

// ---------- Viec moi (D43) ----------

public enum JobSort
{
    /// <summary>Gan noi xuat phat truoc; don chua ghim vi tri xep sau (D57).</summary>
    Distance,
    /// <summary>Gio hen som nhat truoc.</summary>
    Time
}

public class JobBoardQuery : PageQuery
{
    /// <summary>Loc theo mot khu vuc trong cac khu vuc cua nhan vien (khong bat buoc).</summary>
    public int? DistrictId { get; set; }

    public JobSort Sort { get; set; } = JobSort.Distance;
}

/// <summary>Viec moi: KHONG co dia chi chi tiet / ten / SDT lien he (D14).</summary>
public class JobListItem
{
    public int Id { get; set; }
    public string BookingCode { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public PricingType PricingType { get; set; }
    public decimal Quantity { get; set; }
    public decimal TotalPrice { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public DateTime ScheduledStart { get; set; }
    public DateTime ScheduledEnd { get; set; }
    public int DistrictId { get; set; }
    public string DistrictName { get; set; } = string.Empty;
    public string? Note { get; set; }
    /// <summary>Vi tri DA LAM MO (D57): dia chi dung chi co sau khi nhan viec.</summary>
    public double? ApproxLatitude { get; set; }
    public double? ApproxLongitude { get; set; }
    /// <summary>Tinh tu diem da lam mo. null khi don hoac nhan vien chua ghim vi tri.</summary>
    public double? DistanceKm { get; set; }
    /// <summary>Qua moc nay ma chua ai nhan thi don het han.</summary>
    public DateTime ExpiresAt { get; set; }
}

// ---------- Viec cua toi (D45) ----------

public class WorkerBookingQuery : PageQuery
{
    public BookingStatus? Status { get; set; }
}

public class WorkerBookingListItem
{
    public int Id { get; set; }
    public string BookingCode { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public PricingType PricingType { get; set; }
    public decimal Quantity { get; set; }
    public decimal TotalPrice { get; set; }
    public BookingStatus Status { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public DateTime ScheduledStart { get; set; }
    public DateTime ScheduledEnd { get; set; }
    public string DistrictName { get; set; } = string.Empty;
    /// <summary>Chi co khi don con hieu luc (Confirmed/InProgress/Completed).</summary>
    public string? ContactName { get; set; }
}

public class WorkerBookingDetailDto : WorkerBookingListItem
{
    public int ServiceId { get; set; }
    public decimal UnitPrice { get; set; }
    public int DistrictId { get; set; }
    /// <summary>Dia chi + SDT chi tra khi don con hieu luc (D45); khach huy roi thi an.</summary>
    public string? AddressDetail { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? ContactPhone { get; set; }
    public string? Note { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? CancelReason { get; set; }
    public CancelledBy? CancelledBy { get; set; }

    // Server tinh san de giao dien khong tu doan (D45)
    public bool CanStart { get; set; }
    public bool CanComplete { get; set; }
    public bool CanMarkPaid { get; set; }
    /// <summary>Hoa hong HomeClean: so that neu da quyet toan, con lai la du kien (D56).</summary>
    public decimal CommissionAmount { get; set; }
    /// <summary>Som nhat duoc bam "Bat dau" (gio hen - 30 phut).</summary>
    public DateTime StartAvailableAt { get; set; }
    /// <summary>D46: con bo nhan duoc khong (Confirmed va con >= 4h).</summary>
    public bool CanRelease { get; set; }
    /// <summary>Han cuoi bo nhan (gio hen - 4h).</summary>
    public DateTime ReleaseDeadline { get; set; }

    /// <summary>Danh gia cua khach cho viec nay, chi khi dang hien (D49).</summary>
    public ReviewDto? Review { get; set; }

    public List<BookingHistoryDto> History { get; set; } = [];
}

public class ReleaseJobRequest
{
    [System.ComponentModel.DataAnnotations.StringLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    public string? Reason { get; set; }
}
