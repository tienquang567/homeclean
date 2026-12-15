using System.ComponentModel.DataAnnotations;
using HomeCleaning.Application.Common;

namespace HomeCleaning.Application.Bookings;

// ---------- Danh gia (D48, D49) ----------

public class CreateReviewRequest
{
    [Required(ErrorMessage = "Vui lòng chọn số sao.")]
    [Range(1, 5, ErrorMessage = "Số sao từ 1 đến 5.")]
    public int? Rating { get; set; }

    [StringLength(1000, ErrorMessage = "Nhận xét tối đa 1000 ký tự.")]
    public string? Comment { get; set; }
}

/// <summary>Mot danh gia gan voi mot don (khach xem cua minh, nhan vien xem tren viec cua minh).</summary>
public class ReviewDto
{
    public int Id { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    /// <summary>false = Admin da an (khach van thay danh gia cua chinh minh).</summary>
    public bool IsVisible { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>Nhan vien xem danh gia ve minh: khong co ten khach (D49).</summary>
public class WorkerReviewItem
{
    public int Id { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
    public int BookingId { get; set; }
    public string BookingCode { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
}

public class AdminReviewQuery : PageQuery
{
    public bool? IsVisible { get; set; }

    [Range(1, 5, ErrorMessage = "Số sao từ 1 đến 5.")]
    public int? Rating { get; set; }
}

public class AdminReviewItem
{
    public int Id { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public bool IsVisible { get; set; }
    public DateTime CreatedAt { get; set; }
    public int BookingId { get; set; }
    public string BookingCode { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public int? WorkerId { get; set; }
    public string? WorkerName { get; set; }
}

public class ReviewVisibilityRequest
{
    [Required(ErrorMessage = "Vui lòng chọn hiện hoặc ẩn.")]
    public bool? IsVisible { get; set; }
}
