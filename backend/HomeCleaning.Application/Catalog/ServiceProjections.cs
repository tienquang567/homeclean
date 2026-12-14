using System.Linq.Expressions;
using HomeCleaning.Core.Entities;

namespace HomeCleaning.Application.Catalog;

/// <summary>Chuyen Service -> DTO ngay trong cau SQL (dung chung cho trang cong khai va Admin).</summary>
internal static class ServiceProjections
{
    public static readonly Expression<Func<Service, ServiceDto>> Public = s => new ServiceDto
    {
        Id = s.Id,
        Name = s.Name,
        Description = s.Description,
        CategoryId = s.CategoryId,
        CategoryName = s.Category.Name,
        PricingType = s.PricingType,
        Price = s.Price,
        DurationMinutes = s.DurationMinutes,
        MinQuantity = s.MinQuantity,
        MaxQuantity = s.MaxQuantity,
        ImageUrl = s.ImageUrl
    };

    public static readonly Expression<Func<Service, AdminServiceDto>> Admin = s => new AdminServiceDto
    {
        Id = s.Id,
        Name = s.Name,
        Description = s.Description,
        CategoryId = s.CategoryId,
        CategoryName = s.Category.Name,
        PricingType = s.PricingType,
        Price = s.Price,
        DurationMinutes = s.DurationMinutes,
        MinQuantity = s.MinQuantity,
        MaxQuantity = s.MaxQuantity,
        ImageUrl = s.ImageUrl,
        IsActive = s.IsActive,
        CategoryIsActive = s.Category.IsActive,
        CreatedAt = s.CreatedAt,
        UpdatedAt = s.UpdatedAt
    };
}
