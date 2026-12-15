using System.ComponentModel.DataAnnotations;
using HomeCleaning.Application.Common;
using HomeCleaning.Core.Enums;

namespace HomeCleaning.Application.Catalog;

// ---------- Danh muc (Admin, CT-01) ----------

public class SaveCategoryRequest
{
    [Required(ErrorMessage = "Vui lòng nhập tên danh mục.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Tên danh mục từ 2 đến 100 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}

public class AdminCategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int ServiceCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

// ---------- Dich vu (Admin, SV-01, D37) ----------

public class SaveServiceRequest : IValidatableObject
{
    public const decimal MaxQuantityLimit = 1000;
    /// <summary>Toi thieu cho Fixed va PerHour; PerSqm duoc tu 1 phut/m² (D55).</summary>
    public const int MinDurationMinutes = 15;

    [Required(ErrorMessage = "Vui lòng nhập tên dịch vụ.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Tên dịch vụ từ 3 đến 150 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mô tả.")]
    [StringLength(4000, MinimumLength = 10, ErrorMessage = "Mô tả từ 10 đến 4000 ký tự.")]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn danh mục.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn cách tính giá.")]
    public PricingType? PricingType { get; set; }

    [Range(typeof(decimal), "1000", "100000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Giá từ 1.000 đến 100.000.000 đ.")]
    public decimal Price { get; set; }

    /// <summary>Fixed: tong so phut; PerHour: phut cho 1 gio; PerSqm: phut uoc tinh cho 1 m², khong anh huong gia (D55).</summary>
    [Range(1, 1440, ErrorMessage = "Số phút phải từ 1 đến 1440.")]
    public int DurationMinutes { get; set; }

    public decimal? MinQuantity { get; set; }
    public decimal? MaxQuantity { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Quy tac phu thuoc nhieu truong (D37). Chi chay khi cac truong rieng le da hop le.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Price != decimal.Truncate(Price))
            yield return new ValidationResult("Giá phải là số nguyên (đồng).", [nameof(Price)]);

        if (PricingType != Core.Enums.PricingType.PerSqm && DurationMinutes < MinDurationMinutes)
            yield return new ValidationResult("Thời lượng từ 15 đến 1440 phút.", [nameof(DurationMinutes)]);

        if (PricingType == Core.Enums.PricingType.Fixed)
        {
            if (MinQuantity is not null || MaxQuantity is not null)
                yield return new ValidationResult("Dịch vụ trọn gói không có số lượng tối thiểu/tối đa.", [nameof(MinQuantity)]);
            yield break;
        }

        if (MinQuantity is null)
            yield return new ValidationResult("Vui lòng nhập số lượng tối thiểu.", [nameof(MinQuantity)]);
        else if (MinQuantity <= 0 || MinQuantity > MaxQuantityLimit)
            yield return new ValidationResult("Số lượng tối thiểu phải lớn hơn 0 và không quá 1000.", [nameof(MinQuantity)]);

        if (MaxQuantity is null)
            yield return new ValidationResult("Vui lòng nhập số lượng tối đa.", [nameof(MaxQuantity)]);
        else if (MaxQuantity <= 0 || MaxQuantity > MaxQuantityLimit)
            yield return new ValidationResult("Số lượng tối đa phải lớn hơn 0 và không quá 1000.", [nameof(MaxQuantity)]);
        else if (MinQuantity is not null && MaxQuantity < MinQuantity)
            yield return new ValidationResult("Số lượng tối đa phải lớn hơn hoặc bằng tối thiểu.", [nameof(MaxQuantity)]);
    }
}

public class AdminServiceQuery : PageQuery
{
    [StringLength(100)]
    public string? Q { get; set; }
    public int? CategoryId { get; set; }
    public bool? IsActive { get; set; }
}

/// <summary>Dich vu cho trang cong khai (SV-05, SV-06) va cho Admin (them IsActive, CategoryIsActive, ngay thang).</summary>
public class ServiceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public PricingType PricingType { get; set; }
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
    public decimal? MinQuantity { get; set; }
    public decimal? MaxQuantity { get; set; }
    public string? ImageUrl { get; set; }
}

public class AdminServiceDto : ServiceDto
{
    public bool IsActive { get; set; }
    public bool CategoryIsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

// ---------- Cong khai (SV-05) ----------

public class PublicServiceQuery : PageQuery
{
    [StringLength(100)]
    public string? Q { get; set; }
    public int? CategoryId { get; set; }
}
