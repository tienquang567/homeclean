using System.Net;
using System.Net.Http.Json;
using HomeCleaning.Core.Enums;
using HomeCleaning.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static HomeCleaning.Tests.Infrastructure.TestHelpers;

namespace HomeCleaning.Tests.Auth;

/// <summary>AC AU-1 ... AU-4, AU-6 (AU-5 khoa tai khoan = N/A, xem D25) + dang nhap, ho so, doi mat khau.</summary>
[Collection("api")]
public class AuthTests
{
    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;

    public AuthTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ---------- AU-1 ----------
    [Fact]
    public async Task AU1_Register_Customer_Returns201_And_PasswordIsHashed()
    {
        var email = NewEmail();
        var res = await _client.RegisterAsync("Customer", email);

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var json = await res.ReadJsonAsync();
        Assert.Equal("Customer", json.GetProperty("role").GetString());
        Assert.False(json.TryGetProperty("passwordHash", out _));

        var user = await _factory.WithDbAsync(db => db.Users.AsNoTracking().SingleAsync(u => u.Email == email));
        Assert.Equal(UserRole.Customer, user.Role);
        Assert.NotEqual(ValidPassword, user.PasswordHash);
        Assert.DoesNotContain(ValidPassword, user.PasswordHash);
        Assert.True(user.PasswordHash.Length > 50);
    }

    [Theory]
    [InlineData("khong-phai-email", ValidPhone, ValidPassword)]
    [InlineData("a@test.local", "123", ValidPassword)]          // SDT sai
    [InlineData("a@test.local", ValidPhone, "short1")]          // < 8 ky tu
    [InlineData("a@test.local", ValidPhone, "chiCoChuCai")]     // khong co so
    [InlineData("a@test.local", ValidPhone, "12345678")]        // khong co chu
    public async Task Register_InvalidInput_Returns400_ValidationFailed(string email, string phone, string password)
    {
        var res = await _client.RegisterAsync("Customer", email, password, phone);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await res.ReadCodeAsync());
    }

    // ---------- AU-2 ----------
    [Fact]
    public async Task AU2_Register_DuplicateEmail_DifferentCase_Returns409()
    {
        var email = NewEmail();
        Assert.Equal(HttpStatusCode.Created, (await _client.RegisterAsync("Customer", email)).StatusCode);

        var res = await _client.RegisterAsync("Worker", email.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("AUTH_EMAIL_EXISTS", await res.ReadCodeAsync());
    }

    // ---------- AU-3 ----------
    [Theory]
    [InlineData("Admin")]
    [InlineData("admin")]
    [InlineData("Provider")]   // vai tro cu cua v2, khong con hop le (D28)
    [InlineData("3")]
    [InlineData("")]
    public async Task AU3_Register_AdminOrInvalidAccountType_IsRejected(string accountType)
    {
        var email = NewEmail();
        var res = await _client.RegisterAsync(accountType, email);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await res.ReadCodeAsync());
        Assert.False(await _factory.WithDbAsync(db => db.Users.AnyAsync(u => u.Email == email)));
    }

    [Fact]
    public async Task AU3_Register_NumericAccountType_IsRejected()
    {
        var email = NewEmail();
        var res = await _client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            accountType = 3, fullName = "Test User", email, phone = ValidPhone, password = ValidPassword
        });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.False(await _factory.WithDbAsync(db => db.Users.AnyAsync(u => u.Email == email)));
    }

    [Fact]
    public async Task AU3_Register_MissingAccountType_Returns400()
    {
        var res = await _client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            fullName = "Test User", email = NewEmail(), phone = ValidPhone, password = ValidPassword
        });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task AU3_Register_ExtraRoleField_IsIgnored_RoleStaysCustomer()
    {
        var email = NewEmail();
        var res = await _client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            accountType = "Customer", role = "Admin", roleId = 3, fullName = "Test User",
            email, phone = ValidPhone, password = ValidPassword
        });

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var user = await _factory.WithDbAsync(db => db.Users.AsNoTracking().SingleAsync(u => u.Email == email));
        Assert.Equal(UserRole.Customer, user.Role);
        Assert.False(await _factory.WithDbAsync(db => db.Users.AnyAsync(u => u.Email == email && u.Role == UserRole.Admin)));
    }

    // ---------- AU-4 ----------
    [Fact]
    public async Task AU4_Register_Worker_CreatesUserAndPendingProfile()
    {
        var email = NewEmail();
        var res = await _client.RegisterAsync("Worker", email);

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var json = await res.ReadJsonAsync();
        Assert.Equal("Worker", json.GetProperty("role").GetString());
        Assert.Equal("Pending", json.GetProperty("workerApprovalStatus").GetString());

        var (user, profile) = await _factory.WithDbAsync(async db =>
        {
            var u = await db.Users.AsNoTracking().SingleAsync(x => x.Email == email);
            var p = await db.WorkerProfiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == u.Id);
            return (u, p);
        });
        Assert.Equal(UserRole.Worker, user.Role);
        Assert.NotNull(profile);
        Assert.Equal(WorkerApprovalStatus.Pending, profile!.ApprovalStatus);
    }

    [Fact]
    public async Task AU4_Register_WorkerWithDuplicateEmail_LeavesNoOrphanProfile()
    {
        var email = NewEmail();
        await _client.RegisterAsync("Customer", email);
        var before = await _factory.WithDbAsync(db => db.WorkerProfiles.CountAsync());

        var res = await _client.RegisterAsync("Worker", email);

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal(before, await _factory.WithDbAsync(db => db.WorkerProfiles.CountAsync()));
    }

    // ---------- Dang nhap (AU-03) ----------
    [Fact]
    public async Task Login_Success_ReturnsTokenAndUser_EmailIsCaseInsensitive()
    {
        var email = NewEmail();
        await _client.RegisterAsync("Customer", email);

        var res = await _client.LoginAsync("  " + email.ToUpperInvariant() + " ");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var json = await res.ReadJsonAsync();
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("accessToken").GetString()));
        Assert.Equal(email, json.GetProperty("user").GetProperty("email").GetString());
        Assert.True(json.GetProperty("expiresAtUtc").GetDateTime() > DateTime.UtcNow.AddMinutes(50));
    }

    [Fact]
    public async Task Login_WrongPassword_And_UnknownEmail_GiveSameGenericError()
    {
        var email = NewEmail();
        await _client.RegisterAsync("Customer", email);

        var wrongPw = await _client.LoginAsync(email, "SaiMatKhau999");
        var unknown = await _client.LoginAsync(NewEmail());

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPw.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal("AUTH_INVALID_CREDENTIALS", await wrongPw.ReadCodeAsync());
        Assert.Equal("AUTH_INVALID_CREDENTIALS", await unknown.ReadCodeAsync());
        Assert.Equal((await wrongPw.ReadJsonAsync()).GetProperty("title").GetString(),
                     (await unknown.ReadJsonAsync()).GetProperty("title").GetString());
    }

    [Fact]
    public async Task Login_DisabledAccount_IsRejected_OnlyAfterCorrectPassword()
    {
        var email = NewEmail();
        await _client.RegisterAsync("Customer", email);
        await _factory.WithDbAsync(async db =>
        {
            var u = await db.Users.SingleAsync(x => x.Email == email);
            u.IsActive = false;
            await db.SaveChangesAsync();
        });

        var correct = await _client.LoginAsync(email);
        var wrong = await _client.LoginAsync(email, "SaiMatKhau999");

        Assert.Equal(HttpStatusCode.Forbidden, correct.StatusCode);
        Assert.Equal("AUTH_ACCOUNT_DISABLED", await correct.ReadCodeAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode); // khong lo tai khoan co ton tai/bi khoa
    }

    // ---------- AU-6 ----------
    [Fact]
    public async Task AU6_NoToken_Returns401_WithCode()
    {
        var res = await _client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        Assert.Equal("AUTH_REQUIRED", await res.ReadCodeAsync());
    }

    [Fact]
    public async Task AU6_GarbageToken_Returns401()
    {
        var res = await _client.SendAsync(HttpMethod.Get, "/api/v1/auth/me", "khong.phai.token");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task AU6_ExpiredToken_Returns401()
    {
        var email = NewEmail();
        await _client.RegisterAsync("Customer", email);
        var id = await _factory.WithDbAsync(db => db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync());

        var res = await _client.SendAsync(HttpMethod.Get, "/api/v1/auth/me", CreateExpiredToken(id, "Customer"));

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        Assert.Equal("AUTH_REQUIRED", await res.ReadCodeAsync());
    }

    [Fact]
    public async Task AU6_WrongRole_Returns403_AndAdminIsAllowed()
    {
        var customerToken = await _client.RegisterAndLoginAsync("Customer", NewEmail());
        var workerToken = await _client.RegisterAndLoginAsync("Worker", NewEmail());
        var adminEmail = await CreateAdminAsync(_factory);
        var adminToken = (await (await _client.LoginAsync(adminEmail)).ReadJsonAsync()).GetProperty("accessToken").GetString();

        var asCustomer = await _client.SendAsync(HttpMethod.Get, "/api/v1/_test/admin-only", customerToken);
        var asWorker = await _client.SendAsync(HttpMethod.Get, "/api/v1/_test/admin-only", workerToken);
        var asAdmin = await _client.SendAsync(HttpMethod.Get, "/api/v1/_test/admin-only", adminToken);
        var anonymous = await _client.GetAsync("/api/v1/_test/admin-only");

        Assert.Equal(HttpStatusCode.Forbidden, asCustomer.StatusCode);
        Assert.Equal("AUTH_FORBIDDEN", await asCustomer.ReadCodeAsync());
        Assert.Equal(HttpStatusCode.Forbidden, asWorker.StatusCode);
        Assert.Equal(HttpStatusCode.OK, asAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task AU6_TokenOfDisabledAccount_Returns401()
    {
        var email = NewEmail();
        var token = await _client.RegisterAndLoginAsync("Customer", email);
        await _factory.WithDbAsync(async db =>
        {
            var u = await db.Users.SingleAsync(x => x.Email == email);
            u.IsActive = false;
            await db.SaveChangesAsync();
        });

        // Chua tung goi API voi token nay nen chua co cache => kiem tra IsActive that
        var res = await _client.SendAsync(HttpMethod.Get, "/api/v1/auth/me", token);

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    // ---------- Ho so ca nhan, doi mat khau (AU-05) ----------
    [Fact]
    public async Task Me_ReturnsCurrentUser_ForWorkerIncludesApprovalStatus()
    {
        var email = NewEmail();
        var token = await _client.RegisterAndLoginAsync("Worker", email);

        var res = await _client.SendAsync(HttpMethod.Get, "/api/v1/auth/me", token);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var json = await res.ReadJsonAsync();
        Assert.Equal(email, json.GetProperty("email").GetString());
        Assert.Equal("Worker", json.GetProperty("role").GetString());
        Assert.Equal("Pending", json.GetProperty("workerApprovalStatus").GetString());
    }

    [Fact]
    public async Task UpdateProfile_ChangesOnlyOwnProfile()
    {
        var emailA = NewEmail();
        var emailB = NewEmail();
        var tokenA = await _client.RegisterAndLoginAsync("Customer", emailA);
        await _client.RegisterAsync("Customer", emailB);

        var res = await _client.SendAsync(HttpMethod.Put, "/api/v1/users/me", tokenA,
            new { fullName = "Tên Mới", phone = "0987654321", address = "1 Phố Huế, Hà Nội", id = 999999, email = "hack@test.local" });

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var a = await _factory.WithDbAsync(db => db.Users.AsNoTracking().SingleAsync(u => u.Email == emailA));
        var b = await _factory.WithDbAsync(db => db.Users.AsNoTracking().SingleAsync(u => u.Email == emailB));
        Assert.Equal("Tên Mới", a.FullName);
        Assert.Equal("0987654321", a.Phone);
        Assert.Equal("1 Phố Huế, Hà Nội", a.Address);
        Assert.NotEqual("Tên Mới", b.FullName);             // nguoi khac khong bi anh huong
        Assert.Equal(emailA, a.Email);                       // email khong doi duoc qua API nay
    }

    [Fact]
    public async Task UpdateProfile_InvalidPhone_Returns400()
    {
        var token = await _client.RegisterAndLoginAsync("Customer", NewEmail());

        var res = await _client.SendAsync(HttpMethod.Put, "/api/v1/users/me", token,
            new { fullName = "Tên Mới", phone = "abc" });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await res.ReadCodeAsync());
    }

    [Fact]
    public async Task UpdateProfile_WithoutToken_Returns401()
    {
        var res = await _client.SendAsync(HttpMethod.Put, "/api/v1/users/me", null,
            new { fullName = "Tên Mới", phone = ValidPhone });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_Success_NewPasswordWorks_OldDoesNot()
    {
        var email = NewEmail();
        var token = await _client.RegisterAndLoginAsync("Customer", email);

        var res = await _client.SendAsync(HttpMethod.Post, "/api/v1/auth/change-password", token,
            new { currentPassword = ValidPassword, newPassword = "MatKhauMoi456" });

        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.LoginAsync(email, "MatKhauMoi456")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.LoginAsync(email, ValidPassword)).StatusCode);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrent_Returns400_NotChanged()
    {
        var email = NewEmail();
        var token = await _client.RegisterAndLoginAsync("Customer", email);

        var res = await _client.SendAsync(HttpMethod.Post, "/api/v1/auth/change-password", token,
            new { currentPassword = "SaiMatKhau999", newPassword = "MatKhauMoi456" });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("AUTH_WRONG_PASSWORD", await res.ReadCodeAsync());
        Assert.Equal(HttpStatusCode.OK, (await _client.LoginAsync(email, ValidPassword)).StatusCode);
    }

    [Fact]
    public async Task ChangePassword_WeakOrSameAsOld_Returns400()
    {
        var token = await _client.RegisterAndLoginAsync("Customer", NewEmail());

        var weak = await _client.SendAsync(HttpMethod.Post, "/api/v1/auth/change-password", token,
            new { currentPassword = ValidPassword, newPassword = "yeu" });
        var same = await _client.SendAsync(HttpMethod.Post, "/api/v1/auth/change-password", token,
            new { currentPassword = ValidPassword, newPassword = ValidPassword });

        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, same.StatusCode);
    }

    // ---------- Gioi han toc do (D25) ----------
    [Fact]
    public async Task RateLimit_AuthEndpoints_Returns429_AfterLimit()
    {
        using var limited = new TestApiFactory(authPerMinute: 3);
        await ((IAsyncLifetime)limited).InitializeAsync();
        try
        {
            var client = limited.CreateClient();
            var codes = new List<HttpStatusCode>();
            for (var i = 0; i < 5; i++)
                codes.Add((await client.LoginAsync(NewEmail())).StatusCode);

            Assert.Equal(3, codes.Count(c => c == HttpStatusCode.Unauthorized));
            Assert.Equal(2, codes.Count(c => c == HttpStatusCode.TooManyRequests));

            var blocked = await client.LoginAsync(NewEmail());
            Assert.Equal("RATE_LIMITED", await blocked.ReadCodeAsync());
        }
        finally
        {
            await ((IAsyncLifetime)limited).DisposeAsync();
        }
    }
}
