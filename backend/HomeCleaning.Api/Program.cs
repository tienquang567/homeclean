using System.Threading.RateLimiting;
using HomeCleaning.Api.Auth;
using HomeCleaning.Api.Errors;
using HomeCleaning.Api.Files;
using HomeCleaning.Api.Jobs;
using Microsoft.Extensions.FileProviders;
using HomeCleaning.Application;
using HomeCleaning.Application.Bookings;
using HomeCleaning.Application.Interfaces;
using HomeCleaning.Application.Wallet;
using HomeCleaning.Infrastructure;
using HomeCleaning.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(o =>
        // Enum doc/ghi dang chuoi ("Customer"), khong nhan so (D24)
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)))
    .ConfigureApiBehaviorOptions(o =>
        // Loi validate -> ProblemDetails co "code" = VALIDATION_FAILED va danh sach loi theo truong (D23)
        o.InvalidModelStateResponseFactory = context =>
        {
            var problem = new ValidationProblemDetails(context.ModelState)
            {
                Status = 400,
                Title = "Dữ liệu không hợp lệ."
            };
            problem.Extensions["code"] = "VALIDATION_FAILED";
            problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
            return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
        });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Dan token nhan duoc tu POST /api/v1/auth/login (khong can go chu 'Bearer')."
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Thieu ConnectionStrings:DefaultConnection trong cau hinh.");
var jwt = AuthSetup.ReadJwtOptions(builder.Configuration);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString, jwt);

// Anh tai len (D39): luu o dia, duong dan tuong doi tinh tu thu muc project Api
var uploadsSetting = builder.Configuration["Uploads:RootPath"];
var fileStorage = new LocalFileStorage(Path.Combine(builder.Environment.ContentRootPath,
    string.IsNullOrWhiteSpace(uploadsSetting) ? "wwwroot/uploads" : uploadsSetting));
builder.Services.AddSingleton<IFileStorage>(fileStorage);

// Quy tac dat lich (D40-D42) doc tu muc "Booking"; thieu muc nao thi dung gia tri mac dinh trong BookingOptions
builder.Services.AddSingleton(builder.Configuration.GetSection("Booking").Get<BookingOptions>() ?? new BookingOptions());

// Vi nhan vien + hoa hong (D56) doc tu muc "Wallet"
var wallet = builder.Configuration.GetSection("Wallet").Get<WalletOptions>() ?? new WalletOptions();
wallet.Validate();
builder.Services.AddSingleton(wallet);
builder.Services.AddJwtAuthentication(jwt);

// Job nen het han don (D47). Khong chay khi test: test goi thang BookingExpiryService cho ket qua chac chan.
if (!builder.Environment.IsEnvironment("Testing"))
    builder.Services.AddHostedService<BookingExpiryWorker>();

builder.Services.AddExceptionHandler<ApiExceptionHandler>();

// Gioi han toc do cho cac endpoint nhay cam cua auth (D25): mac dinh 10 request/phut/IP
var authPerMinute = builder.Configuration.GetValue("RateLimit:AuthPerMinute", 10);
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("auth", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = authPerMinute,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
    options.OnRejected = (context, _) => new ValueTask(ProblemResponses.WriteAsync(
        context.HttpContext, 429, "RATE_LIMITED", "Bạn thao tác quá nhanh. Vui lòng thử lại sau ít phút."));
});

// CORS: chi cho phep origin cua frontend (cau hinh trong appsettings: Cors:AllowedOrigins)
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

// "--seed-demo": chi tao du lieu demo roi thoat, khong mo API (D53)
if (DemoSeedCommand.IsRequested(args))
{
    Console.OutputEncoding = System.Text.Encoding.UTF8;
    Environment.ExitCode = await DemoSeedCommand.RunAsync(app, args);
    return;
}

app.UseExceptionHandler(_ => { }); // noi dung loi do ApiExceptionHandler ghi

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // Seed Admin (chi khi da cau hinh Seed:AdminEmail / Seed:AdminPassword bang user-secrets). Khong lam sap app neu DB chua san sang.
    using var scope = app.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var created = await DbSeeder.SeedAdminAsync(
            db,
            scope.ServiceProvider.GetRequiredService<IPasswordService>(),
            app.Configuration["Seed:AdminEmail"],
            app.Configuration["Seed:AdminPassword"],
            app.Configuration["Seed:AdminFullName"]);
        if (created) logger.LogInformation("Da tao tai khoan Admin tu cau hinh Seed.");
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Khong seed duoc Admin. Hay chay 'dotnet ef database update' truoc.");
    }
}
else if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(fileStorage.RootPath),
    RequestPath = LocalFileStorage.RequestPath,
    // Trinh duyet khong duoc tu doan kieu file khac voi Content-Type
    OnPrepareResponse = ctx => ctx.Context.Response.Headers["X-Content-Type-Options"] = "nosniff"
});

app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Cho phep project test dung WebApplicationFactory<Program>
public partial class Program { }
