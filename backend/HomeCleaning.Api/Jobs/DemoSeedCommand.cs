using System.Text.RegularExpressions;
using HomeCleaning.Application.Auth;
using HomeCleaning.Application.Bookings;
using HomeCleaning.Application.Interfaces;
using HomeCleaning.Application.Wallet;
using HomeCleaning.Infrastructure.Data;

namespace HomeCleaning.Api.Jobs;

/// <summary>Lenh "dotnet run --launch-profile http -- --seed-demo [--reset]" (D53): tao du lieu demo roi thoat, khong mo API.</summary>
public static class DemoSeedCommand
{
    public static bool IsRequested(string[] args) => args.Contains("--seed-demo");

    /// <returns>Ma thoat: 0 = xong, 1 = loi.</returns>
    public static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        if (!app.Environment.IsDevelopment())
            return Fail("Chỉ tạo dữ liệu demo được ở môi trường Development.");

        var password = app.Configuration["Seed:DemoPassword"];
        if (string.IsNullOrWhiteSpace(password) || !Regex.IsMatch(password, ValidationPatterns.Password))
            return Fail("Thiếu Seed:DemoPassword hoặc mật khẩu chưa đạt (8–100 ký tự, gồm cả chữ và số).\n"
                + "Đặt bằng: dotnet user-secrets set \"Seed:DemoPassword\" \"<mật khẩu của bạn>\"");

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwords = scope.ServiceProvider.GetRequiredService<IPasswordService>();
        try
        {
            await DbSeeder.SeedAdminAsync(db, passwords, app.Configuration["Seed:AdminEmail"],
                app.Configuration["Seed:AdminPassword"], app.Configuration["Seed:AdminFullName"]);

            var seeder = new DemoSeeder(db, passwords, scope.ServiceProvider.GetRequiredService<BookingOptions>(),
                scope.ServiceProvider.GetRequiredService<WalletOptions>(), DateTime.UtcNow);
            var result = await seeder.SeedAsync(password, reset: args.Contains("--reset"));

            Console.WriteLine(result.Created
                ? $"Đã tạo dữ liệu demo: {result.Users} tài khoản, {result.Services} dịch vụ, {result.Bookings} đơn, {result.Reviews} đánh giá."
                : "Đã có dữ liệu demo nên không làm gì. Muốn làm mới: thêm --reset (xoá và tạo lại các đơn của khách demo).");
            return 0;
        }
        catch (Exception ex)
        {
            return Fail("Không tạo được dữ liệu demo: " + ex.GetBaseException().Message);
        }
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }
}
