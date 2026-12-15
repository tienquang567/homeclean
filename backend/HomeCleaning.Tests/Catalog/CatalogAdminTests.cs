using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using HomeCleaning.Tests.Infrastructure;
using static HomeCleaning.Tests.Infrastructure.TestHelpers;

namespace HomeCleaning.Tests.Catalog;

/// <summary>AC SV-1 ... SV-8 (S3): Admin quan ly danh muc/dich vu/anh (D37, D39) + trang dich vu cong khai (D38).</summary>
[Collection("api")]
public class CatalogAdminTests
{
    private const string AdminCategories = "/api/v1/admin/categories";
    private const string AdminServices = "/api/v1/admin/services";
    private const string PublicServices = "/api/v1/services";

    private static readonly byte[] PngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpgHeader = [0xFF, 0xD8, 0xFF, 0xE0];

    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;

    public CatalogAdminTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ---------- helpers ----------
    private static string Unique(string prefix) => $"{prefix} {Guid.NewGuid():N}"[..(prefix.Length + 9)];

    private async Task<int> CreateCategoryAsync(string admin, string? name = null, bool isActive = true)
    {
        var res = await _client.SendAsync(HttpMethod.Post, AdminCategories, admin,
            new { name = name ?? Unique("Danh mục"), description = "Mô tả", isActive });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.ReadJsonAsync()).GetProperty("id").GetInt32();
    }

    private static Dictionary<string, object?> ServiceBody(int categoryId, string? name = null) => new()
    {
        ["name"] = name ?? Unique("Dọn nhà"),
        ["description"] = "Dọn dẹp, lau chùi nhà cửa theo giờ.",
        ["categoryId"] = categoryId,
        ["pricingType"] = "PerHour",
        ["price"] = 120000,
        ["durationMinutes"] = 60,
        ["minQuantity"] = 2,
        ["maxQuantity"] = 8,
        ["isActive"] = true
    };

    private async Task<JsonElement> CreateServiceAsync(string admin, Dictionary<string, object?> body)
    {
        var res = await _client.SendAsync(HttpMethod.Post, AdminServices, admin, body);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return await res.ReadJsonAsync();
    }

    private Task<HttpResponseMessage> UploadAsync(string admin, int serviceId, byte[]? content, string fileName = "anh.png",
        string contentType = "image/png")
    {
        var form = new MultipartFormDataContent();
        if (content is null)
            form.Add(new StringContent("x"), "other"); // co form nhung khong co file
        else
        {
            var file = new ByteArrayContent(content);
            file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(file, "file", fileName);
        }
        var req = new HttpRequestMessage(HttpMethod.Post, $"{AdminServices}/{serviceId}/image") { Content = form }.WithBearer(admin);
        return _client.SendAsync(req);
    }

    private static byte[] FakeImage(byte[] header, int size)
    {
        var bytes = new byte[size];
        header.CopyTo(bytes, 0);
        return bytes;
    }

    private string DiskPath(string publicUrl) =>
        Path.Combine(_factory.UploadsRoot, publicUrl["/uploads/".Length..].Replace('/', Path.DirectorySeparatorChar));

    // ---------- SV-1 ----------
    [Fact]
    public async Task SV1_CreateService_AppearsInPublicList_And_Detail()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var categoryId = await CreateCategoryAsync(admin);

        var created = await CreateServiceAsync(admin, ServiceBody(categoryId));
        var id = created.GetProperty("id").GetInt32();
        Assert.Equal("PerHour", created.GetProperty("pricingType").GetString());
        Assert.Equal(120000m, created.GetProperty("price").GetDecimal());
        Assert.True(created.GetProperty("isActive").GetBoolean());

        // Khach chua dang nhap van xem duoc
        var list = await (await _client.GetAsync($"{PublicServices}?categoryId={categoryId}")).ReadJsonAsync();
        Assert.Equal(1, list.GetProperty("total").GetInt32());
        Assert.Equal(id, list.GetProperty("items")[0].GetProperty("id").GetInt32());
        Assert.False(list.GetProperty("items")[0].TryGetProperty("isActive", out _)); // DTO cong khai khong lo truong quan tri

        var detail = await _client.GetAsync($"{PublicServices}/{id}");
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        var json = await detail.ReadJsonAsync();
        Assert.Equal(2m, json.GetProperty("minQuantity").GetDecimal());
        Assert.Equal(8m, json.GetProperty("maxQuantity").GetDecimal());
    }

    [Fact]
    public async Task SV1_FixedService_HasNoQuantityLimits_And_UpdateChangesPrice()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var categoryId = await CreateCategoryAsync(admin);
        var body = ServiceBody(categoryId);
        body["pricingType"] = "Fixed";
        body["minQuantity"] = null;
        body["maxQuantity"] = null;
        body["durationMinutes"] = 180;

        var created = await CreateServiceAsync(admin, body);
        Assert.Equal(JsonValueKind.Null, created.GetProperty("minQuantity").ValueKind);

        body["price"] = 450000;
        var id = created.GetProperty("id").GetInt32();
        var updated = await _client.SendAsync(HttpMethod.Put, $"{AdminServices}/{id}", admin, body);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(450000m, (await updated.ReadJsonAsync()).GetProperty("price").GetDecimal());

        var missing = await _client.SendAsync(HttpMethod.Put, $"{AdminServices}/999999", admin, body);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    // ---------- SV-2 ----------
    [Theory]
    [InlineData("price-zero", "Price")]
    [InlineData("price-decimal", "Price")]
    [InlineData("fixed-with-min", "MinQuantity")]
    [InlineData("perhour-no-min", "MinQuantity")]
    [InlineData("perhour-no-max", "MaxQuantity")]
    [InlineData("max-less-than-min", "MaxQuantity")]
    [InlineData("no-pricing-type", "PricingType")]
    [InlineData("duration-too-short", "DurationMinutes")]
    [InlineData("fixed-duration-too-short", "DurationMinutes")]
    [InlineData("persqm-duration-zero", "DurationMinutes")]
    [InlineData("persqm-duration-too-long", "DurationMinutes")]
    [InlineData("name-too-short", "Name")]
    public async Task SV2_InvalidService_Returns400_WithFieldError(string scenario, string field)
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var body = ServiceBody(1);
        switch (scenario)
        {
            case "price-zero": body["price"] = 0; break;
            case "price-decimal": body["price"] = 150000.5m; break;
            case "fixed-with-min": body["pricingType"] = "Fixed"; body["maxQuantity"] = null; break;
            case "perhour-no-min": body["minQuantity"] = null; break;
            case "perhour-no-max": body["maxQuantity"] = null; break;
            case "max-less-than-min": body["minQuantity"] = 5; body["maxQuantity"] = 3; break;
            case "no-pricing-type": body.Remove("pricingType"); break;
            case "duration-too-short": body["durationMinutes"] = 14; break;
            case "fixed-duration-too-short":
                body["pricingType"] = "Fixed"; body["minQuantity"] = null; body["maxQuantity"] = null;
                body["durationMinutes"] = 14; break;
            case "persqm-duration-zero": body["pricingType"] = "PerSqm"; body["durationMinutes"] = 0; break;
            case "persqm-duration-too-long": body["pricingType"] = "PerSqm"; body["durationMinutes"] = 1441; break;
            case "name-too-short": body["name"] = "A"; break;
        }

        var res = await _client.SendAsync(HttpMethod.Post, AdminServices, admin, body);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var json = await res.ReadJsonAsync();
        Assert.Equal("VALIDATION_FAILED", json.GetProperty("code").GetString());
        Assert.True(json.GetProperty("errors").TryGetProperty(field, out _), $"thieu loi cho truong {field}");
    }

    // D55: theo m² duoc it hon 15 phut/m²; sua va bat/tat deu di qua PUT
    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public async Task SV2_PerSqmService_AllowsShortDuration_OnCreateAndUpdate(int minutes)
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var body = ServiceBody(await CreateCategoryAsync(admin));
        body["pricingType"] = "PerSqm";
        body["durationMinutes"] = minutes;
        body["minQuantity"] = 30;
        body["maxQuantity"] = 150;

        var created = await CreateServiceAsync(admin, body);
        Assert.Equal(minutes, created.GetProperty("durationMinutes").GetInt32());

        body["isActive"] = false;
        var id = created.GetProperty("id").GetInt32();
        var updated = await _client.SendAsync(HttpMethod.Put, $"{AdminServices}/{id}", admin, body);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.False((await updated.ReadJsonAsync()).GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task SV2_UnknownCategory_Returns400()
    {
        var admin = await AdminTokenAsync(_factory, _client);

        var res = await _client.SendAsync(HttpMethod.Post, AdminServices, admin, ServiceBody(999999));

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await res.ReadCodeAsync());
    }

    // ---------- SV-3 ----------
    [Fact]
    public async Task SV3_NonImageRenamedToJpg_Returns400_FileInvalid()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var id = (await CreateServiceAsync(admin, ServiceBody(await CreateCategoryAsync(admin)))).GetProperty("id").GetInt32();
        var exe = FakeImage("MZ"u8.ToArray(), 1024); // dau file .exe

        var res = await UploadAsync(admin, id, exe, "virus.jpg", "image/jpeg");

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("FILE_INVALID", await res.ReadCodeAsync());
        Assert.False(Directory.Exists(Path.Combine(_factory.UploadsRoot, "services"))
                     && Directory.EnumerateFiles(Path.Combine(_factory.UploadsRoot, "services"), "*.jpg").Any(f => new FileInfo(f).Length == 1024));
    }

    // ---------- SV-4 ----------
    [Fact]
    public async Task SV4_TooLarge_Or_NoFile_Returns400_FileInvalid()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var id = (await CreateServiceAsync(admin, ServiceBody(await CreateCategoryAsync(admin)))).GetProperty("id").GetInt32();

        var tooLarge = await UploadAsync(admin, id, FakeImage(PngHeader, 2 * 1024 * 1024 + 1));
        Assert.Equal(HttpStatusCode.BadRequest, tooLarge.StatusCode);
        Assert.Equal("FILE_INVALID", await tooLarge.ReadCodeAsync());

        // Vuot ca gioi han request 10 MB -> ASP.NET khong doc duoc form -> 400 (khong phai 500)
        var huge = await UploadAsync(admin, id, FakeImage(PngHeader, 11 * 1024 * 1024));
        Assert.Equal(HttpStatusCode.BadRequest, huge.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await huge.ReadCodeAsync());

        var noFile = await UploadAsync(admin, id, null);
        Assert.Equal(HttpStatusCode.BadRequest, noFile.StatusCode);
        Assert.Equal("FILE_INVALID", await noFile.ReadCodeAsync());
    }

    [Fact]
    public async Task SV4_ValidImage_IsServed_And_ReplacingDeletesOldFile()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var id = (await CreateServiceAsync(admin, ServiceBody(await CreateCategoryAsync(admin)))).GetProperty("id").GetInt32();

        // Ten file nguoi dung gui ("../../hack.png") khong duoc dung
        var first = await UploadAsync(admin, id, FakeImage(PngHeader, 2048), "../../hack.png");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var firstUrl = (await first.ReadJsonAsync()).GetProperty("imageUrl").GetString()!;
        Assert.Matches("^/uploads/services/[0-9a-f]{32}\\.png$", firstUrl);
        Assert.True(File.Exists(DiskPath(firstUrl)));

        var served = await _client.GetAsync(firstUrl);
        Assert.Equal(HttpStatusCode.OK, served.StatusCode);
        Assert.Equal("image/png", served.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", served.Headers.GetValues("X-Content-Type-Options").Single());

        // Anh moi (jpg) thay anh cu -> file cu bi xoa
        var second = await UploadAsync(admin, id, FakeImage(JpgHeader, 2048), "anh.jpg", "image/jpeg");
        var secondUrl = (await second.ReadJsonAsync()).GetProperty("imageUrl").GetString()!;
        Assert.EndsWith(".jpg", secondUrl);
        Assert.False(File.Exists(DiskPath(firstUrl)));
        Assert.True(File.Exists(DiskPath(secondUrl)));

        // Go anh
        var removed = await _client.SendAsync(HttpMethod.Delete, $"{AdminServices}/{id}/image", admin);
        Assert.Equal(JsonValueKind.Null, (await removed.ReadJsonAsync()).GetProperty("imageUrl").ValueKind);
        Assert.False(File.Exists(DiskPath(secondUrl)));
    }

    // ---------- SV-5 ----------
    [Fact]
    public async Task SV5_InactiveService_IsHiddenPublicly_ButVisibleToAdmin()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var categoryId = await CreateCategoryAsync(admin);
        var body = ServiceBody(categoryId);
        var id = (await CreateServiceAsync(admin, body)).GetProperty("id").GetInt32();

        body["isActive"] = false;
        (await _client.SendAsync(HttpMethod.Put, $"{AdminServices}/{id}", admin, body)).EnsureSuccessStatusCode();

        var list = await (await _client.GetAsync($"{PublicServices}?categoryId={categoryId}")).ReadJsonAsync();
        Assert.Equal(0, list.GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{PublicServices}/{id}")).StatusCode);

        var adminView = await _client.SendAsync(HttpMethod.Get, $"{AdminServices}/{id}", admin);
        Assert.False((await adminView.ReadJsonAsync()).GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task SV5_InactiveCategory_HidesItsServices_And_Category()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var name = Unique("Danh mục tắt");
        var categoryId = await CreateCategoryAsync(admin, name);
        var id = (await CreateServiceAsync(admin, ServiceBody(categoryId))).GetProperty("id").GetInt32();

        var off = await _client.SendAsync(HttpMethod.Put, $"{AdminCategories}/{categoryId}", admin,
            new { name, description = "Mô tả", isActive = false });
        Assert.Equal(HttpStatusCode.OK, off.StatusCode);
        Assert.Equal(1, (await off.ReadJsonAsync()).GetProperty("serviceCount").GetInt32());

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{PublicServices}/{id}")).StatusCode);
        var publicCategories = await (await _client.GetAsync("/api/v1/categories")).ReadJsonAsync();
        Assert.DoesNotContain(publicCategories.EnumerateArray(), c => c.GetProperty("id").GetInt32() == categoryId);

        var adminList = await _client.SendAsync(HttpMethod.Get, $"{AdminServices}?categoryId={categoryId}", admin);
        var item = (await adminList.ReadJsonAsync()).GetProperty("items")[0];
        Assert.True(item.GetProperty("isActive").GetBoolean());
        Assert.False(item.GetProperty("categoryIsActive").GetBoolean());
    }

    // ---------- SV-6 ----------
    [Fact]
    public async Task SV6_FilterByKeyword_And_Category()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var categoryId = await CreateCategoryAsync(admin);
        var keyword = Guid.NewGuid().ToString("N")[..10];
        await CreateServiceAsync(admin, ServiceBody(categoryId, $"Giặt sofa {keyword}"));
        await CreateServiceAsync(admin, ServiceBody(categoryId, Unique("Vệ sinh kính")));

        var byKeyword = await (await _client.GetAsync($"{PublicServices}?q={keyword}")).ReadJsonAsync();
        Assert.Equal(1, byKeyword.GetProperty("total").GetInt32());
        Assert.Contains(keyword, byKeyword.GetProperty("items")[0].GetProperty("name").GetString());

        var byCategory = await (await _client.GetAsync($"{PublicServices}?categoryId={categoryId}&pageSize=1")).ReadJsonAsync();
        Assert.Equal(2, byCategory.GetProperty("total").GetInt32());
        Assert.Equal(1, byCategory.GetProperty("items").GetArrayLength());

        var badPage = await _client.GetAsync($"{PublicServices}?pageSize=51");
        Assert.Equal(HttpStatusCode.BadRequest, badPage.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await badPage.ReadCodeAsync());
    }

    // ---------- SV-7 ----------
    [Theory]
    [InlineData("Customer")]
    [InlineData("Worker")]
    public async Task SV7_NonAdmin_Returns403(string accountType)
    {
        var token = await _client.RegisterAndLoginAsync(accountType, NewEmail());

        foreach (var url in new[] { AdminServices, AdminCategories })
        {
            var res = await _client.SendAsync(HttpMethod.Get, url, token);
            Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        }
        var create = await _client.SendAsync(HttpMethod.Post, AdminServices, token, ServiceBody(1));
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    [Fact]
    public async Task SV7_Anonymous_Returns401()
    {
        var res = await _client.GetAsync(AdminServices);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        Assert.Equal("AUTH_REQUIRED", await res.ReadCodeAsync());
    }

    // ---------- SV-8 ----------
    [Fact]
    public async Task SV8_DuplicateCategoryName_Returns409()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var name = Unique("Danh mục trùng");
        await CreateCategoryAsync(admin, name);

        var dup = await _client.SendAsync(HttpMethod.Post, AdminCategories, admin, new { name = name.ToUpperInvariant(), isActive = true });
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
        Assert.Equal("CATEGORY_NAME_EXISTS", await dup.ReadCodeAsync());

        var otherId = await CreateCategoryAsync(admin);
        var rename = await _client.SendAsync(HttpMethod.Put, $"{AdminCategories}/{otherId}", admin, new { name, isActive = true });
        Assert.Equal(HttpStatusCode.Conflict, rename.StatusCode);

        // Giu nguyen ten cua chinh minh khi sua thi khong bao trung
        var self = await _client.SendAsync(HttpMethod.Put, $"{AdminCategories}/{otherId}", admin,
            new { name = Unique("Đổi tên"), description = "Mới", isActive = true });
        Assert.Equal(HttpStatusCode.OK, self.StatusCode);
    }
}
