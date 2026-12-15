using System.ComponentModel.DataAnnotations;
using HomeCleaning.Application.Common;
using HomeCleaning.Core.Enums;

namespace HomeCleaning.Application.Bookings;

// ---------- Admin xem + huy don (BK-09, D51) ----------

public class AdminBookingQuery : PageQuery
{
    public BookingStatus? Status { get; set; }
    public int? DistrictId { get; set; }
    public int? CustomerId { get; set; }
    public int? WorkerId { get; set; }

    /// <summary>true: chi don da xong, khach chuyen khoan, cho Admin xac nhan da nhan tien (D56).</summary>
    public bool AwaitingTransfer { get; set; }

    /// <summary>Tim theo ma don, ten khach, ten / SDT nguoi lien he.</summary>
    [StringLength(100)]
    public string? Q { get; set; }
}

public class AdminBookingListItem
{
    public int Id { get; set; }
    public string BookingCode { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public BookingStatus Status { get; set; }
    public DateTime ScheduledStart { get; set; }
    public DateTime ScheduledEnd { get; set; }
    public string DistrictName { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int? WorkerId { get; set; }
    public string? WorkerName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminBookingDetailDto : AdminBookingListItem
{
    public int ServiceId { get; set; }
    public PricingType PricingType { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public int DistrictId { get; set; }
    public string AddressDetail { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string ContactName { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string? Note { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string? WorkerPhone { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? CancelReason { get; set; }
    public CancelledBy? CancelledBy { get; set; }
    /// <summary>Admin huy duoc khi don con Pending/Confirmed (D51).</summary>
    public bool CanCancel { get; set; }
    /// <summary>Admin xac nhan da nhan chuyen khoan duoc khong (D56).</summary>
    public bool CanConfirmTransfer { get; set; }
    public decimal CommissionAmount { get; set; }
    public ReviewDto? Review { get; set; }
    public List<BookingHistoryDto> History { get; set; } = [];
}

public class AdminCancelBookingRequest
{
    [Required(ErrorMessage = "Vui lòng nhập lý do huỷ.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "Lý do từ 5 đến 500 ký tự.")]
    public string Reason { get; set; } = string.Empty;
}
