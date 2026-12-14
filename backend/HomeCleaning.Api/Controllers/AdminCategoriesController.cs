using HomeCleaning.Api.Auth;
using HomeCleaning.Application.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeCleaning.Api.Controllers;

/// <summary>Admin quan ly danh muc (CT-01). Khong co xoa: tat bang IsActive (D37).</summary>
[ApiController]
[Route("api/v1/admin/categories")]
[Authorize(Roles = AuthRoles.Admin)]
public class AdminCategoriesController : ControllerBase
{
    private readonly AdminCatalogService _catalog;

    public AdminCategoriesController(AdminCatalogService catalog) => _catalog = catalog;

    /// <summary>Tat ca danh muc (ca dang tat), kem so dich vu.</summary>
    [HttpGet]
    public Task<List<AdminCategoryDto>> List(CancellationToken ct) => _catalog.ListCategoriesAsync(ct);

    [HttpPost]
    public async Task<ActionResult<AdminCategoryDto>> Create(SaveCategoryRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await _catalog.CreateCategoryAsync(request, ct));

    [HttpPut("{id:int}")]
    public Task<AdminCategoryDto> Update(int id, SaveCategoryRequest request, CancellationToken ct) =>
        _catalog.UpdateCategoryAsync(id, request, ct);
}
