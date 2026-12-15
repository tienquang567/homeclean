using System.ComponentModel.DataAnnotations;
using HomeCleaning.Application.Catalog;
using HomeCleaning.Application.Common;
using HomeCleaning.Core.Enums;

namespace HomeCleaning.Application.Workers;

/// <summary>Nhan vien cap nhat ho so + khu vuc lam viec (WK-01).</summary>
public class UpdateWorkerProfileRequest : IValidatableObject
{
    [Required(ErrorMessage = "Vui lòng nhập phần giới thiệu.")]
    [StringLength(2000, MinimumLength = 20, ErrorMessage = "Giới thiệu từ 20 đến 2000 ký tự.")]
    public string Introduction { get; set; } = string.Empty;

    [Range(0, 50, ErrorMessage = "Số năm kinh nghiệm từ 0 đến 50.")]
    public int ExperienceYears { get; set; }

    [StringLength(500, ErrorMessage = "Thông tin nhận tiền tối đa 500 ký tự.")]
    public string? BankInfo { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn khu vực làm việc.")]
    [MinLength(1, ErrorMessage = "Chọn ít nhất một khu vực làm việc.")]
    public List<int> DistrictIds { get; set; } = [];

    /// <summary>Noi xuat phat tren ban do, khong bat buoc; bo trong = xoa ghim (D57).</summary>
    public double? BaseLatitude { get; set; }
    public double? BaseLongitude { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        GeoRules.Validate(BaseLatitude, BaseLongitude, nameof(BaseLatitude), nameof(BaseLongitude));
}

/// <summary>Ly do bat buoc khi Admin tu choi / tam ngung (D35).</summary>
public class ReasonRequest
{
    [Required(ErrorMessage = "Vui lòng nhập lý do.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "Lý do từ 5 đến 1000 ký tự.")]
    public string Reason { get; set; } = string.Empty;
}

/// <summary>Loc danh sach nhan vien cho Admin.</summary>
public class AdminWorkerQuery : PageQuery
{
    public WorkerApprovalStatus? Status { get; set; }

    /// <summary>Tim theo ten, email hoac so dien thoai.</summary>
    [StringLength(100)]
    public string? Q { get; set; }
}

/// <summary>Ho so day du cua mot nhan vien (nhan vien xem cua minh, Admin xem chi tiet).</summary>
public class WorkerProfileDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    public string Introduction { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }
    public string? BankInfo { get; set; }
    public double? BaseLatitude { get; set; }
    public double? BaseLongitude { get; set; }

    public string ApprovalStatus { get; set; } = string.Empty;
    /// <summary>Ly do tu choi / tam ngung gan nhat.</summary>
    public string? AdminNote { get; set; }
    public DateTime? ApprovedAt { get; set; }

    public int CompletedCount { get; set; }
    public int CancelledByWorkerCount { get; set; }
    public decimal AvgRating { get; set; }
    public int ReviewCount { get; set; }

    public List<DistrictDto> Districts { get; set; } = [];
    /// <summary>Co gioi thieu va it nhat 1 khu vuc -> Admin moi duyet duoc (D35).</summary>
    public bool IsProfileComplete { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>Mot dong trong bang danh sach nhan vien cua Admin.</summary>
public class AdminWorkerListItem
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string ApprovalStatus { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }
    public List<string> DistrictNames { get; set; } = [];
    public bool IsProfileComplete { get; set; }
    public DateTime CreatedAt { get; set; }
}
