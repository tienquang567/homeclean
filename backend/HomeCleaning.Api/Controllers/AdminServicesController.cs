using HomeCleaning.Api.Auth;
using HomeCleaning.Application.Catalog;
using HomeCleaning.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeCleaning.Api.Controllers;

/// <summary>Admin quan ly dich vu + don gia + 1 anh (SV-01, D37, D39). Khong co xoa: tat bang IsActive.</summary>
[ApiController]
[Route("api/v1/admin/services")]
[Authorize(Roles = AuthRoles.Admin)]
public class AdminServicesController : ControllerBase
{
    // Cho phep request lon hon gioi han anh mot chut de service tra loi FILE_INVALID ro rang (thay vi loi ket noi)
    private const long UploadRequestLimit = 10 * 1024 * 1024;

    private readonly AdminCatalogService _catalog;

    public AdminServicesController(AdminCatalogService catalog) => _catalog = catalog;

    /// <summary>Tat ca dich vu (ca dang tat). Loc q, categoryId, isActive; phan trang.</summary>
    [HttpGet]
    public Task<PagedResult<AdminServiceDto>> List([FromQuery] AdminServiceQuery query, CancellationToken ct) =>
        _catalog.ListServicesAsync(query, ct);

    [HttpGet("{id:int}")]
    public Task<AdminServiceDto> Get(int id, CancellationToken ct) => _catalog.GetServiceAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<AdminServiceDto>> Create(SaveServiceRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await _catalog.CreateServiceAsync(request, ct));

    [HttpPut("{id:int}")]
    public Task<AdminServiceDto> Update(int id, SaveServiceRequest request, CancellationToken ct) =>
        _catalog.UpdateServiceAsync(id, request, ct);

    /// <summary>Tai anh (multipart, truong "file"): jpg/png/webp, toi da 2 MB. Thay anh cu.</summary>
    [HttpPost("{id:int}/image")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(UploadRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadRequestLimit)]
    public async Task<AdminServiceDto> UploadImage(int id, IFormFile? file, CancellationToken ct)
    {
        await using var stream = file?.OpenReadStream();
        return await _catalog.SetServiceImageAsync(id, stream, file?.Length ?? 0, ct);
    }

    [HttpDelete("{id:int}/image")]
    public Task<AdminServiceDto> RemoveImage(int id, CancellationToken ct) => _catalog.RemoveServiceImageAsync(id, ct);
}
