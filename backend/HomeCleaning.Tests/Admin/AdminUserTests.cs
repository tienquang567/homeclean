using System.Net;
using System.Text.Json;
using HomeCleaning.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static HomeCleaning.Tests.Infrastructure.BookingFlow;
using static HomeCleaning.Tests.Infrastructure.TestHelpers;

namespace HomeCleaning.Tests.Admin;

/// <summary>AC AD-1, AD-2 + danh sach / chi tiet nguoi dung (S7, AD-01, D50).</summary>
[Collection("api")]
public class AdminUserTests
{
    private const string Url = "/api/v1/admin/users";

    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;
    private readonly BookingFlow _flow;

    public AdminUserTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _flow = new BookingFlow(factory, _client);
    }

    private Task<HttpResponseMessage> PatchAsync(string token, int id, string action) =>
        _client.SendAsync(HttpMethod.Patch, $"{Url}/{id}/{action}", token);

    // ---------- AD-1: khoa co hieu luc ngay ----------

    [Fact]
    public async Task AD1_LockCustomer_OldTokenRejectedImmediately_LoginDisabled_UnlockRestores()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var email = NewEmail();
        var token = await _client.RegisterAndLoginAsync("Customer", email);
        var id = await _factory.WithDbAsync(db => db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync());

        // Goi 1 lan de cache "dang hoat dong" -> khoa phai xoa cache, khong doi 60 giay
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(HttpMethod.Get, "/api/v1/auth/me", token)).StatusCode);

        var locked = await PatchAsync(admin, id, "lock");
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
        Assert.False((await locked.ReadJsonAsync()).GetProperty("isActive").GetBoolean());

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(HttpMethod.Get, "/api/v1/auth/me", token)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(HttpMethod.Get, "/api/v1/bookings", token)).StatusCode);
        var login = await _client.LoginAsync(email);
        Assert.Equal(HttpStatusCode.Forbidden, login.StatusCode);
        Assert.Equal("AUTH_ACCOUNT_DISABLED", await login.ReadCodeAsync());

        // Khoa lan 2: khong loi, khong doi gi
        Assert.Equal(HttpStatusCode.OK, (await PatchAsync(admin, id, "lock")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await PatchAsync(admin, id, "unlock")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.LoginAsync(email)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(HttpMethod.Get, "/api/v1/auth/me", token)).StatusCode);
    }

    [Fact]
    public async Task AD1_LockedWorker_CannotUseJobBoard()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var (worker, workerId) = await _flow.ApprovedWorkerAsync(3);
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(HttpMethod.Get, "/api/v1/jobs", worker)).StatusCode);

        await PatchAsync(admin, workerId, "lock");
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(HttpMethod.Get, "/api/v1/jobs", worker)).StatusCode);
    }

    // ---------- AD-2: khong khoa duoc Admin ----------

    [Fact]
    public async Task AD2_CannotLockAdmin_IncludingSelf()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var me = await (await _client.SendAsync(HttpMethod.Get, "/api/v1/auth/me", admin)).ReadJsonAsync();
        var myId = me.GetProperty("id").GetInt32();
        var otherAdminEmail = await CreateAdminAsync(_factory);
        var otherId = await _factory.WithDbAsync(db => db.Users.Where(u => u.Email == otherAdminEmail).Select(u => u.Id).SingleAsync());

        foreach (var id in new[] { myId, otherId })
        {
            var res = await PatchAsync(admin, id, "lock");
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
            Assert.Equal("USER_LOCK_NOT_ALLOWED", await res.ReadCodeAsync());
        }
        Assert.True(await _factory.WithDbAsync(db => db.Users.Where(u => u.Id == myId).Select(u => u.IsActive).SingleAsync()));
        Assert.Equal(HttpStatusCode.NotFound, (await PatchAsync(admin, 999999, "lock")).StatusCode);
    }

    // ---------- Danh sach + chi tiet ----------

    [Fact]
    public async Task List_FiltersByRoleActiveAndSearch()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var email = NewEmail();
        await _client.RegisterAndLoginAsync("Worker", email);
        var id = await _factory.WithDbAsync(db => db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync());

        var byEmail = await (await _client.SendAsync(HttpMethod.Get, $"{Url}?q={email}", admin)).ReadJsonAsync();
        var row = Assert.Single(byEmail.GetProperty("items").EnumerateArray());
        Assert.Equal(id, row.GetProperty("id").GetInt32());
        Assert.Equal("Worker", row.GetProperty("role").GetString());
        Assert.Equal("Pending", row.GetProperty("approvalStatus").GetString());
        Assert.False(row.TryGetProperty("passwordHash", out _));

        var workers = await (await _client.SendAsync(HttpMethod.Get, $"{Url}?role=Worker&pageSize=50", admin)).ReadJsonAsync();
        Assert.All(workers.GetProperty("items").EnumerateArray(), i => Assert.Equal("Worker", i.GetProperty("role").GetString()));

        await PatchAsync(admin, id, "lock");
        var lockedList = await (await _client.SendAsync(HttpMethod.Get, $"{Url}?isActive=false&q={email}", admin)).ReadJsonAsync();
        Assert.Equal(1, lockedList.GetProperty("total").GetInt32());
        var activeList = await (await _client.SendAsync(HttpMethod.Get, $"{Url}?isActive=true&q={email}", admin)).ReadJsonAsync();
        Assert.Equal(0, activeList.GetProperty("total").GetInt32());

        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(HttpMethod.Get, $"{Url}?role=Boss", admin)).StatusCode);
    }

    [Fact]
    public async Task Detail_ShowsBookingAndWorkerCounts()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var (customer, customerId) = await _flow.UserAsync("Customer");
        var (worker, workerId) = await _flow.ApprovedWorkerAsync(4);
        var serviceId = await _flow.ServiceAsync();
        var a = await _flow.BookingAsync(customer, serviceId, 4, Start(9, daysAhead: 3));
        await _flow.BookingAsync(customer, serviceId, 4, Start(15, daysAhead: 3));
        await _flow.AcceptAsync(worker, a);

        var c = await (await _client.SendAsync(HttpMethod.Get, $"{Url}/{customerId}", admin)).ReadJsonAsync();
        Assert.Equal(2, c.GetProperty("bookingCount").GetInt32());
        Assert.Equal(2, c.GetProperty("activeBookingCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, c.GetProperty("worker").ValueKind);

        var w = await (await _client.SendAsync(HttpMethod.Get, $"{Url}/{workerId}", admin)).ReadJsonAsync();
        Assert.Equal("Approved", w.GetProperty("worker").GetProperty("approvalStatus").GetString());
        Assert.Equal(1, w.GetProperty("worker").GetProperty("activeJobCount").GetInt32());

        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(HttpMethod.Get, $"{Url}/999999", admin)).StatusCode);
    }
}
