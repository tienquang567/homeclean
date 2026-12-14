using HomeCleaning.Core.Enums;

namespace HomeCleaning.Core.Entities;

/// <summary>Dich vu do Admin (nen tang) dinh nghia va dinh gia (D28, D30). Ap dung cho moi khu vuc.</summary>
public class Service
{
    public int Id { get; set; }
    public int CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public PricingType PricingType { get; set; }

    /// <summary>Don gia (Fixed: gia tron goi; PerHour: gia/gio; PerSqm: gia/m2).</summary>
    public decimal Price { get; set; }

    /// <summary>D02: Fixed = tong thoi luong; PerHour/PerSqm = so phut cho moi don vi.</summary>
    public int DurationMinutes { get; set; }

    /// <summary>Gioi han so luong khi dat (chi dung cho PerHour/PerSqm).</summary>
    public decimal? MinQuantity { get; set; }
    public decimal? MaxQuantity { get; set; }

    /// <summary>D15 (v3): mot anh do Admin tai len.</summary>
    public string? ImageUrl { get; set; }

    /// <summary>Tat = an khoi danh sach va khong dat duoc (SERVICE_NOT_AVAILABLE).</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Category Category { get; set; } = null!;
}
