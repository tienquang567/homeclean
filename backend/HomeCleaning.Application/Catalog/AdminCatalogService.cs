using HomeCleaning.Application.Common;
using HomeCleaning.Application.Interfaces;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Catalog;

/// <summary>Admin quan ly danh muc (CT-01) va dich vu + anh (SV-01). Khong xoa, chi bat/tat (D37).</summary>
public class AdminCatalogService
{
    private const string ImageFolder = "services";

    private readonly IAppDbContext _db;
    private readonly IFileStorage _files;
    private readonly TimeProvider _time;

    public AdminCatalogService(IAppDbContext db, IFileStorage files, TimeProvider time)
    {
        _db = db;
        _files = files;
        _time = time;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    // ================= Danh muc =================

    public Task<List<AdminCategoryDto>> ListCategoriesAsync(CancellationToken ct) =>
        _db.Categories.AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new AdminCategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive,
                ServiceCount = c.Services.Count,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(ct);

    public async Task<AdminCategoryDto> CreateCategoryAsync(SaveCategoryRequest req, CancellationToken ct)
    {
        var name = req.Name.Trim();
        await EnsureCategoryNameFreeAsync(name, null, ct);

        var category = new Category
        {
            Name = name,
            Description = req.Description?.Trim() ?? string.Empty,
            IsActive = req.IsActive,
            CreatedAt = Now
        };
        _db.Categories.Add(category);
        await SaveCategoryAsync(name, null, ct);
        return await GetCategoryAsync(category.Id, ct);
    }

    public async Task<AdminCategoryDto> UpdateCategoryAsync(int id, SaveCategoryRequest req, CancellationToken ct)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw AppException.NotFound("Không tìm thấy danh mục.");

        var name = req.Name.Trim();
        await EnsureCategoryNameFreeAsync(name, id, ct);

        category.Name = name;
        category.Description = req.Description?.Trim() ?? string.Empty;
        category.IsActive = req.IsActive; // tat danh muc -> dich vu ben trong an khoi trang cong khai (D38)
        await SaveCategoryAsync(name, id, ct);
        return await GetCategoryAsync(id, ct);
    }

    private async Task<AdminCategoryDto> GetCategoryAsync(int id, CancellationToken ct) =>
        (await ListCategoriesAsync(ct)).Single(c => c.Id == id);

    // Ten danh muc duy nhat (collation SQL Server khong phan biet hoa thuong)
    private async Task EnsureCategoryNameFreeAsync(string name, int? exceptId, CancellationToken ct)
    {
        if (await _db.Categories.AnyAsync(c => c.Name == name && c.Id != exceptId, ct))
            throw CategoryNameExists();
    }

    // Hai Admin cung tao mot ten cung luc: index unique chan lai -> tra 409 thay vi 500
    private async Task SaveCategoryAsync(string name, int? exceptId, CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            if (await _db.Categories.AsNoTracking().AnyAsync(c => c.Name == name && c.Id != exceptId, ct))
                throw CategoryNameExists();
            throw;
        }
    }

    private static AppException CategoryNameExists() =>
        AppException.Conflict("CATEGORY_NAME_EXISTS", "Tên danh mục đã tồn tại.");

    // ================= Dich vu =================

    public Task<PagedResult<AdminServiceDto>> ListServicesAsync(AdminServiceQuery query, CancellationToken ct)
    {
        var q = _db.Services.AsNoTracking().AsQueryable();

        if (query.CategoryId is { } categoryId)
            q = q.Where(s => s.CategoryId == categoryId);
        if (query.IsActive is { } isActive)
            q = q.Where(s => s.IsActive == isActive);
        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.Trim();
            q = q.Where(s => s.Name.Contains(term));
        }

        return q.OrderByDescending(s => s.UpdatedAt).ThenByDescending(s => s.Id)
            .Select(ServiceProjections.Admin)
            .ToPagedAsync(query, ct);
    }

    public async Task<AdminServiceDto> GetServiceAsync(int id, CancellationToken ct) =>
        await _db.Services.AsNoTracking().Where(s => s.Id == id).Select(ServiceProjections.Admin).FirstOrDefaultAsync(ct)
        ?? throw ServiceNotFound();

    public async Task<AdminServiceDto> CreateServiceAsync(SaveServiceRequest req, CancellationToken ct)
    {
        await EnsureCategoryExistsAsync(req.CategoryId, ct);

        var now = Now;
        var service = new Service { CreatedAt = now };
        Apply(service, req, now);
        _db.Services.Add(service);
        await _db.SaveChangesAsync(ct);
        return await GetServiceAsync(service.Id, ct);
    }

    public async Task<AdminServiceDto> UpdateServiceAsync(int id, SaveServiceRequest req, CancellationToken ct)
    {
        var service = await _db.Services.FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw ServiceNotFound();
        await EnsureCategoryExistsAsync(req.CategoryId, ct);

        // Doi gia chi anh huong don moi: don da dat luu gia rieng (D01, D37)
        Apply(service, req, Now);
        await _db.SaveChangesAsync(ct);
        return await GetServiceAsync(id, ct);
    }

    private static void Apply(Service service, SaveServiceRequest req, DateTime now)
    {
        var pricingType = req.PricingType!.Value;
        service.Name = req.Name.Trim();
        service.Description = req.Description.Trim();
        service.CategoryId = req.CategoryId;
        service.PricingType = pricingType;
        service.Price = req.Price;
        service.DurationMinutes = req.DurationMinutes;
        // Tron goi: so luong luon la 1, khong luu Min/Max (D37)
        service.MinQuantity = pricingType == PricingType.Fixed ? null : req.MinQuantity;
        service.MaxQuantity = pricingType == PricingType.Fixed ? null : req.MaxQuantity;
        service.IsActive = req.IsActive;
        service.UpdatedAt = now;
    }

    private async Task EnsureCategoryExistsAsync(int categoryId, CancellationToken ct)
    {
        if (!await _db.Categories.AnyAsync(c => c.Id == categoryId, ct))
            throw AppException.BadRequest("VALIDATION_FAILED", "Danh mục không tồn tại.");
    }

    private static AppException ServiceNotFound() => AppException.NotFound("Không tìm thấy dịch vụ.");

    // ================= Anh dich vu (D39) =================

    /// <summary>Kiem tra kich thuoc + noi dung, luu file moi, cap nhat ImageUrl roi moi xoa file cu.</summary>
    public async Task<AdminServiceDto> SetServiceImageAsync(int id, Stream? content, long length, CancellationToken ct)
    {
        var service = await _db.Services.FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw ServiceNotFound();

        if (content is null || length <= 0)
            throw FileInvalid("Vui lòng chọn một ảnh.");
        if (length > ImageFiles.MaxBytes)
            throw FileInvalid("Ảnh tối đa 2 MB.");

        using var buffer = new MemoryStream((int)length);
        await content.CopyToAsync(buffer, ct);
        if (buffer.Length > ImageFiles.MaxBytes)
            throw FileInvalid("Ảnh tối đa 2 MB.");
        var bytes = buffer.ToArray();

        var extension = ImageFiles.DetectExtension(bytes)
            ?? throw FileInvalid("Chỉ nhận ảnh JPG, PNG hoặc WEBP.");

        var newUrl = await _files.SaveAsync(bytes, ImageFolder, extension, ct);
        var oldUrl = service.ImageUrl;
        service.ImageUrl = newUrl;
        service.UpdatedAt = Now;
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            _files.Delete(newUrl); // DB loi -> khong de lai file mo coi
            throw;
        }

        _files.Delete(oldUrl);
        return await GetServiceAsync(id, ct);
    }

    public async Task<AdminServiceDto> RemoveServiceImageAsync(int id, CancellationToken ct)
    {
        var service = await _db.Services.FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw ServiceNotFound();
        var oldUrl = service.ImageUrl;
        if (oldUrl is not null)
        {
            service.ImageUrl = null;
            service.UpdatedAt = Now;
            await _db.SaveChangesAsync(ct);
            _files.Delete(oldUrl);
        }
        return await GetServiceAsync(id, ct);
    }

    private static AppException FileInvalid(string message) => AppException.BadRequest("FILE_INVALID", message);
}
