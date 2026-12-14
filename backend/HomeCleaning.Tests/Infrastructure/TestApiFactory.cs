using HomeCleaning.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HomeCleaning.Tests.Infrastructure;

/// <summary>
/// Chay API that trong bo nho, tren database SQL Server rieng (ten ngau nhien) tu tao bang migration va tu xoa khi xong (D26).
/// Moi factory = mot database, nen cac test khong anh huong DB that "HomeCleaning".
/// </summary>
public class TestApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string JwtKey = "khoa-bi-mat-chi-dung-cho-test-khong-dung-that-1234567890";
    public const string JwtIssuer = "HomeCleaning";
    public const string JwtAudience = "HomeCleaning.Client";

    private readonly int _authPerMinute;
    private readonly string _connectionString;

    public TestApiFactory() : this(authPerMinute: 1000) { }

    internal TestApiFactory(int authPerMinute)
    {
        _authPerMinute = authPerMinute;
        var suffix = Guid.NewGuid().ToString("N")[..8];
        _connectionString = $"Server=.\\SQLEXPRESS;Database=HomeCleaning_Test_{suffix};Trusted_Connection=True;TrustServerCertificate=True";
        UploadsRoot = Path.Combine(Path.GetTempPath(), "HomeCleaning_TestUploads_" + suffix);
    }

    /// <summary>Thu muc anh tai len rieng cho lan chay test (khong ghi vao wwwroot cua project), tu xoa khi xong.</summary>
    public string UploadsRoot { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", _connectionString);
        builder.UseSetting("Jwt:Key", JwtKey);
        builder.UseSetting("RateLimit:AuthPerMinute", _authPerMinute.ToString());
        builder.UseSetting("Uploads:RootPath", UploadsRoot);

        builder.ConfigureServices(services =>
            // Nap controller thu nghiem (RoleProbeController) de kiem tra 403 theo vai tro
            services.AddControllers().AddApplicationPart(typeof(TestApiFactory).Assembly));
    }

    public async Task InitializeAsync()
    {
        await using var db = CreateDb();
        await db.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync(); // dong host truoc de nha ket noi DB
        await using var db = CreateDb();
        await db.Database.EnsureDeletedAsync();
        if (Directory.Exists(UploadsRoot)) Directory.Delete(UploadsRoot, recursive: true);
    }

    private AppDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(_connectionString).Options);

    /// <summary>Chay thao tac truc tiep tren DB (de dat du lieu / kiem tra ket qua).</summary>
    public async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public Task WithDbAsync(Func<AppDbContext, Task> action) =>
        WithDbAsync<int>(async db => { await action(db); return 0; });
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<TestApiFactory> { }
