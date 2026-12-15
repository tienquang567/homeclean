using System.ComponentModel.DataAnnotations;
using HomeCleaning.Application.Auth;
using HomeCleaning.Application.Common;
using HomeCleaning.Core.Enums;

namespace HomeCleaning.Application.Bookings;

// Khong co WorkerId / gia / CustomerId trong request: server tu quyet (D40, quy tac 5). Truong la trong body bi bo qua.

/// <summary>Tinh thu gia + kiem tra gio, khong luu (BK-9).</summary>
public class QuoteBookingRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn dịch vụ.")]
    public int ServiceId { get; set; }

    /// <summary>Kem mui gio, vi du "2026-12-20T08:00:00+07:00".</summary>
    [Required(ErrorMessage = "Vui lòng chọn ngày giờ.")]
    public DateTimeOffset? ScheduledStart { get; set; }

    /// <summary>So gio / so m2. Tron goi: bo trong hoac 1.</summary>
    public decimal? Quantity { get; set; }
}

public class CreateBookingRequest : QuoteBookingRequest, IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn khu vực.")]
    public int DistrictId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ.")]
    [StringLength(300, MinimumLength = 5, ErrorMessage = "Địa chỉ từ 5 đến 300 ký tự.")]
    public string AddressDetail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên người liên hệ.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Tên người liên hệ từ 2 đến 100 ký tự.")]
    public string ContactName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(ValidationPatterns.Phone, ErrorMessage = ValidationPatterns.PhoneMessage)]
    public string ContactPhone { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Ghi chú tối đa 1000 ký tự.")]
    public string? Note { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn cách thanh toán.")]
    public PaymentMethod? PaymentMethod { get; set; }

    /// <summary>Vi tri ghim tren ban do, khong bat buoc (D57).</summary>
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        GeoRules.Validate(Latitude, Longitude, nameof(Latitude), nameof(Longitude));
}

public class CancelBookingRequest
{
    [StringLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    public string? Reason { get; set; }
}

public class CustomerBookingQuery : PageQuery
{
    public BookingStatus? Status { get; set; }
}

public class QuoteResponse
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public PricingType PricingType { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Quantity { get; set; }
    public decimal TotalPrice { get; set; }
    public int DurationMinutes { get; set; }
    public DateTime ScheduledStart { get; set; }
    public DateTime ScheduledEnd { get; set; }
    /// <summary>Het han cho nhan neu tao don ngay bay gio.</summary>
    public DateTime ExpiresAt { get; set; }
}

public class BookingListItem
{
    public int Id { get; set; }
    public string BookingCode { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public BookingStatus Status { get; set; }
    public DateTime ScheduledStart { get; set; }
    public DateTime ScheduledEnd { get; set; }
    public string DistrictName { get; set; } = string.Empty;
    public PricingType PricingType { get; set; }
    public decimal Quantity { get; set; }
    public decimal TotalPrice { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    /// <summary>Ten nhan vien, chi co khi don da co nguoi nhan (D41).</summary>
    public string? WorkerName { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>Thong tin nhan vien khach duoc thay sau khi co nguoi nhan (D41).</summary>
public class WorkerContactDto
{
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public decimal AvgRating { get; set; }
    public int ReviewCount { get; set; }
    public int CompletedCount { get; set; }
}

public class BookingHistoryDto
{
    public BookingStatus? OldStatus { get; set; }
    public BookingStatus NewStatus { get; set; }
    /// <summary>Vai tro nguoi doi: Customer / Worker / Admin; null = he thong.</summary>
    public UserRole? ChangedByRole { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class BookingDetailDto : BookingListItem
{
    public decimal UnitPrice { get; set; }
    public int DistrictId { get; set; }
    public string AddressDetail { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string ContactName { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? CancelReason { get; set; }
    public CancelledBy? CancelledBy { get; set; }
    public WorkerContactDto? Worker { get; set; }
    /// <summary>Tai khoan HomeClean de khach chuyen tien (D56): don chuyen khoan da co nhan vien va chua thanh toan.</summary>
    public string? TransferBankInfo { get; set; }
    /// <summary>Server tinh theo D42 de giao dien khong tu doan.</summary>
    public bool CanCancel { get; set; }
    /// <summary>Han cuoi khach tu huy don da xac nhan (gio hen - 4h).</summary>
    public DateTime CancelDeadline { get; set; }

    /// <summary>Danh gia cua khach cho don nay (ke ca khi Admin da an) - D49.</summary>
    public ReviewDto? Review { get; set; }
    /// <summary>D48: Completed, chua danh gia, con trong 14 ngay.</summary>
    public bool CanReview { get; set; }
    /// <summary>Han cuoi danh gia; null khi chua hoan thanh.</summary>
    public DateTime? ReviewDeadline { get; set; }

    public List<BookingHistoryDto> History { get; set; } = [];
}
