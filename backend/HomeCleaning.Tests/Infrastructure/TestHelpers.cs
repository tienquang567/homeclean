using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using HomeCleaning.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace HomeCleaning.Tests.Infrastructure;

public static class TestHelpers
{
    public const string ValidPassword = "Matkhau123";
    public const string ValidPhone = "0912345678";

    public static string NewEmail() => $"{Guid.NewGuid():N}@test.local";

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage res)
    {
        var text = await res.Content.ReadAsStringAsync(); // doc chuoi de co the doc lai body nhieu lan
        using var doc = JsonDocument.Parse(text);
        return doc.RootElement.Clone();
    }

    /// <summary>Ma loi nghiep vu (truong "code" trong ProblemDetails).</summary>
    public static async Task<string?> ReadCodeAsync(this HttpResponseMessage res)
    {
        var json = await res.ReadJsonAsync();
        return json.TryGetProperty("code", out var code) ? code.GetString() : null;
    }

    public static Task<HttpResponseMessage> RegisterAsync(this HttpClient client, string accountType, string email,
        string password = ValidPassword, string phone = ValidPhone) =>
        client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            accountType, fullName = "Nguyễn Văn Test", email, phone, password
        });

    public static Task<HttpResponseMessage> LoginAsync(this HttpClient client, string email, string password = ValidPassword) =>
        client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });

    /// <summary>Dang ky + dang nhap, tra ve token.</summary>
    public static async Task<string> RegisterAndLoginAsync(this HttpClient client, string accountType, string email)
    {
        (await client.RegisterAsync(accountType, email)).EnsureSuccessStatusCode();
        var res = await client.LoginAsync(email);
        res.EnsureSuccessStatusCode();
        return (await res.ReadJsonAsync()).GetProperty("accessToken").GetString()!;
    }

    public static HttpRequestMessage WithBearer(this HttpRequestMessage request, string? token)
    {
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    public static Task<HttpResponseMessage> SendAsync(this HttpClient client, HttpMethod method, string url,
        string? token, object? body = null)
    {
        var req = new HttpRequestMessage(method, url).WithBearer(token);
        if (body is not null) req.Content = JsonContent.Create(body);
        return client.SendAsync(req);
    }

    /// <summary>Tao truc tiep mot tai khoan Admin trong DB (khong co API dang ky Admin).</summary>
    public static async Task<string> CreateAdminAsync(TestApiFactory factory)
    {
        var email = NewEmail();
        await factory.WithDbAsync(async db =>
        {
            db.Users.Add(new User
            {
                Role = UserRole.Admin, FullName = "Admin Test", Email = email, Phone = ValidPhone,
                PasswordHash = new PasswordService().Hash(ValidPassword),
                CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        });
        return email;
    }

    /// <summary>Tao Admin moi + dang nhap, tra ve token.</summary>
    public static async Task<string> AdminTokenAsync(TestApiFactory factory, HttpClient client)
    {
        var email = await CreateAdminAsync(factory);
        var res = await client.LoginAsync(email);
        res.EnsureSuccessStatusCode();
        return (await res.ReadJsonAsync()).GetProperty("accessToken").GetString()!;
    }

    /// <summary>Tao token ky dung khoa test nhung da het han.</summary>
    public static string CreateExpiredToken(int userId, string role)
    {
        var now = DateTime.UtcNow;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[] { new Claim("sub", userId.ToString()), new Claim("role", role) }),
            Issuer = TestApiFactory.JwtIssuer,
            Audience = TestApiFactory.JwtAudience,
            NotBefore = now.AddHours(-2),
            Expires = now.AddHours(-1),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestApiFactory.JwtKey)), SecurityAlgorithms.HmacSha256)
        });
    }
}

/// <summary>Endpoint chi dung trong test: chi Admin duoc vao (kiem tra 403 theo vai tro).</summary>
[ApiController]
[Route("api/v1/_test/admin-only")]
[Authorize(Roles = "Admin")]
public class RoleProbeController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { ok = true });
}
