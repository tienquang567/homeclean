using HomeCleaning.Application.Common;
using HomeCleaning.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Catalog;

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
}

public class DistrictDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

/// <summary>Du lieu cong khai: danh muc, khu vuc, dich vu (SV-05, SV-06, D38). Khong can dang nhap.</summary>
public class CatalogService
{
    private readonly IAppDbContext _db;

    public CatalogService(IAppDbContext db) => _db = db;

    /// <summary>Chi danh muc dang bat (IsActive).</summary>
    public Task<List<CategoryDto>> GetActiveCategoriesAsync(CancellationToken ct) =>
        _db.Categories.AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Id)
            .Select(c => new CategoryDto { Id = c.Id, Name = c.Name, Description = c.Description, ImageUrl = c.ImageUrl })
            .ToListAsync(ct);

    /// <summary>Khu vuc (giao dien hien nhan "Khu vuc"), sap xep theo id seed.</summary>
    public Task<List<DistrictDto>> GetDistrictsAsync(CancellationToken ct) =>
        _db.Districts.AsNoTracking()
            .OrderBy(d => d.Id)
            .Select(d => new DistrictDto { Id = d.Id, Name = d.Name })
            .ToListAsync(ct);

    /// <summary>D38: chi dich vu dang bat thuoc danh muc dang bat; loc q (ten chua), categoryId.</summary>
    public Task<PagedResult<ServiceDto>> SearchServicesAsync(PublicServiceQuery query, CancellationToken ct)
    {
        var q = _db.Services.AsNoTracking().Where(s => s.IsActive && s.Category.IsActive);

        if (query.CategoryId is { } categoryId)
            q = q.Where(s => s.CategoryId == categoryId);
        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.Trim();
            q = q.Where(s => s.Name.Contains(term));
        }

        return q.OrderBy(s => s.CategoryId).ThenBy(s => s.Name).ThenBy(s => s.Id)
            .Select(ServiceProjections.Public)
            .ToPagedAsync(query, ct);
    }

    /// <summary>Dich vu hoac danh muc dang tat -> 404 (SV-5).</summary>
    public async Task<ServiceDto> GetServiceAsync(int id, CancellationToken ct) =>
        await _db.Services.AsNoTracking()
            .Where(s => s.Id == id && s.IsActive && s.Category.IsActive)
            .Select(ServiceProjections.Public)
            .FirstOrDefaultAsync(ct)
        ?? throw AppException.NotFound("Không tìm thấy dịch vụ.");
}
