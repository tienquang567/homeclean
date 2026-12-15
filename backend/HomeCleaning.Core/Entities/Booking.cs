using HomeCleaning.Core.Enums;

namespace HomeCleaning.Core.Entities;

public class Booking
{
    public int Id { get; set; }

    /// <summary>Ma don hien thi cho nguoi dung. Duy nhat.</summary>
    public string BookingCode { get; set; } = string.Empty;

    /// <summary>Lay tu JWT, khong tin client (rule 7).</summary>
    public int CustomerId { get; set; }

    /// <summary>Nhan vien da nhan viec (D29, D32). Null khi dang tim nhan vien (Pending). FK toi WorkerProfiles.UserId.</summary>
    public int? WorkerId { get; set; }

    /// <summary>Thoi diem nhan vien nhan viec. Null khi chua ai nhan / da bo nhan.</summary>
    public DateTime? AcceptedAt { get; set; }
    public int ServiceId { get; set; }

    // --- Snapshot tai thoi diem dat (D01, rule 9) ---
    public string ServiceName { get; set; } = string.Empty;
    public PricingType PricingType { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Quantity { get; set; }
    public decimal TotalPrice { get; set; }

    // --- Lich hen (UTC) ---
    public DateTime ScheduledStart { get; set; }
    public DateTime ScheduledEnd { get; set; }

    // --- Dia diem va lien he ---
    public int DistrictId { get; set; }
    public string AddressDetail { get; set; } = string.Empty;
    /// <summary>Vi tri khach ghim tren ban do (D57), co the trong. Lo ra cho nhan vien chua nhan don thi phai lam mo.</summary>
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string ContactName { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string? Note { get; set; }

    // --- Trang thai ---
    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    /// <summary>D19: min(CreatedAt + 24h, ScheduledStart - 1h).</summary>
    public DateTime ExpiresAt { get; set; }
    public string? CancelReason { get; set; }
    public CancelledBy? CancelledBy { get; set; }

    // --- Thanh toan don gian (D10) ---
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public DateTime? PaidAt { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    /// <summary>Kiem soat dong thoi: hai thao tac cung luc tren mot don.</summary>
    public byte[] RowVersion { get; set; } = [];

    public User Customer { get; set; } = null!;
    public WorkerProfile? Worker { get; set; }
    public Service Service { get; set; } = null!;
    public District District { get; set; } = null!;
    public ICollection<BookingStatusHistory> StatusHistories { get; set; } = new List<BookingStatusHistory>();
    public Review? Review { get; set; }
}
