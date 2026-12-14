using HomeCleaning.Application.Catalog;
using HomeCleaning.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeCleaning.Api.Controllers;

/// <summary>Du lieu cong khai: danh muc, khu vuc, dich vu (khong can dang nhap).</summary>
[ApiController]
[Route("api/v1")]
[AllowAnonymous]
public class CatalogController : ControllerBase
{
    private readonly CatalogService _catalog;

    public CatalogController(CatalogService catalog) => _catalog = catalog;

    [HttpGet("categories")]
    public Task<List<CategoryDto>> GetCategories(CancellationToken ct) => _catalog.GetActiveCategoriesAsync(ct);

    [HttpGet("districts")]
    public Task<List<DistrictDto>> GetDistricts(CancellationToken ct) => _catalog.GetDistrictsAsync(ct);

    /// <summary>Danh sach dich vu dang ban (SV-05): loc q, categoryId; phan trang.</summary>
    [HttpGet("services")]
    public Task<PagedResult<ServiceDto>> GetServices([FromQuery] PublicServiceQuery query, CancellationToken ct) =>
        _catalog.SearchServicesAsync(query, ct);

    /// <summary>Chi tiet dich vu (SV-06). Dich vu/danh muc dang tat -> 404.</summary>
    [HttpGet("services/{id:int}")]
    public Task<ServiceDto> GetService(int id, CancellationToken ct) => _catalog.GetServiceAsync(id, ct);
}
