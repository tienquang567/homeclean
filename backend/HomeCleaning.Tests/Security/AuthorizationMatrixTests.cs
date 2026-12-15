using System.Net;
using System.Net.Http.Json;
using HomeCleaning.Core.Enums;
using HomeCleaning.Tests.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static HomeCleaning.Tests.Infrastructure.BookingFlow;
using static HomeCleaning.Tests.Infrastructure.TestHelpers;

namespace HomeCleaning.Tests.Security;

/// <summary>
/// Ma tran phan quyen (muc 9.3 v2, D52): moi endpoint can dang nhap -> chua dang nhap 401, sai vai tro 403;
/// tai nguyen cua nguoi khac cung vai tro -> 404. Co them kiem tra "khong sot endpoint" bang cach doc bang route cua app.
/// </summary>
[Collection("api")]
public class AuthorizationMatrixTests
{
    private const string AnyRole = "Any";

    /// <summary>(method, route dung nhu khai bao trong controller, vai tro duoc phep).</summary>
    private static readonly (string Method, string Route, string Role)[] Endpoints =
    [
        // Admin
        ("GET", "api/v1/admin/bookings", "Admin"),
        ("GET", "api/v1/admin/bookings/{id:int}", "Admin"),
        ("GET", "api/v1/admin/bookings/{id:int}/nearest-workers", "Admin"),
        ("PATCH", "api/v1/admin/bookings/{id:int}/cancel", "Admin"),
        ("PATCH", "api/v1/admin/bookings/{id:int}/confirm-transfer", "Admin"),
        ("GET", "api/v1/admin/wallet", "Admin"),
        ("GET", "api/v1/admin/wallet/workers", "Admin"),
        ("GET", "api/v1/admin/wallet/transactions", "Admin"),
        ("GET", "api/v1/admin/wallet/requests", "Admin"),
        ("PATCH", "api/v1/admin/wallet/requests/{id:int}/approve", "Admin"),
        ("PATCH", "api/v1/admin/wallet/requests/{id:int}/reject", "Admin"),
        ("GET", "api/v1/admin/categories", "Admin"),
        ("POST", "api/v1/admin/categories", "Admin"),
        ("PUT", "api/v1/admin/categories/{id:int}", "Admin"),
        ("GET", "api/v1/admin/reviews", "Admin"),
        ("PATCH", "api/v1/admin/reviews/{id:int}/visibility", "Admin"),
        ("GET", "api/v1/admin/services", "Admin"),
        ("GET", "api/v1/admin/services/{id:int}", "Admin"),
        ("POST", "api/v1/admin/services", "Admin"),
        ("PUT", "api/v1/admin/services/{id:int}", "Admin"),
        ("POST", "api/v1/admin/services/{id:int}/image", "Admin"),
        ("DELETE", "api/v1/admin/services/{id:int}/image", "Admin"),
        ("GET", "api/v1/admin/users", "Admin"),
        ("GET", "api/v1/admin/users/{id:int}", "Admin"),
        ("PATCH", "api/v1/admin/users/{id:int}/lock", "Admin"),
        ("PATCH", "api/v1/admin/users/{id:int}/unlock", "Admin"),
        ("GET", "api/v1/admin/workers", "Admin"),
        ("GET", "api/v1/admin/workers/{id:int}", "Admin"),
        ("PATCH", "api/v1/admin/workers/{id:int}/approve", "Admin"),
        ("PATCH", "api/v1/admin/workers/{id:int}/reject", "Admin"),
        ("PATCH", "api/v1/admin/workers/{id:int}/suspend", "Admin"),
        ("PATCH", "api/v1/admin/workers/{id:int}/reactivate", "Admin"),
        ("GET", "api/v1/_test/admin-only", "Admin"),
        // Khach hang
        ("POST", "api/v1/bookings/quote", "Customer"),
        ("GET", "api/v1/bookings/nearby-workers", "Customer"),
        ("POST", "api/v1/bookings", "Customer"),
        ("GET", "api/v1/bookings", "Customer"),
        ("GET", "api/v1/bookings/{id:int}", "Customer"),
        ("GET", "api/v1/bookings/{id:int}/history", "Customer"),
        ("PATCH", "api/v1/bookings/{id:int}/cancel", "Customer"),
        ("POST", "api/v1/bookings/{id:int}/review", "Customer"),
        // Nhan vien
        ("GET", "api/v1/jobs", "Worker"),
        ("POST", "api/v1/jobs/{id:int}/accept", "Worker"),
        ("GET", "api/v1/workers/me/bookings", "Worker"),
        ("GET", "api/v1/workers/me/bookings/{id:int}", "Worker"),
        ("PATCH", "api/v1/workers/me/bookings/{id:int}/start", "Worker"),
        ("PATCH", "api/v1/workers/me/bookings/{id:int}/complete", "Worker"),
        ("PATCH", "api/v1/workers/me/bookings/{id:int}/paid", "Worker"),
        ("PATCH", "api/v1/workers/me/bookings/{id:int}/release", "Worker"),
        ("GET", "api/v1/workers/me/reviews", "Worker"),
        ("GET", "api/v1/workers/me/wallet", "Worker"),
        ("GET", "api/v1/workers/me/wallet/transactions", "Worker"),
        ("GET", "api/v1/workers/me/wallet/requests", "Worker"),
        ("POST", "api/v1/workers/me/wallet/requests", "Worker"),
        ("GET", "api/v1/workers/me/profile", "Worker"),
        ("PUT", "api/v1/workers/me/profile", "Worker"),
        // Moi vai tro da dang nhap
        ("GET", "api/v1/auth/me", AnyRole),
        ("POST", "api/v1/auth/change-password", AnyRole),
        ("PUT", "api/v1/users/me", AnyRole),
    ];

    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;
    private readonly BookingFlow _flow;

    public AuthorizationMatrixTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _flow = new BookingFlow(factory, _client);
    }

    private static string Normalize(string route) => route.TrimStart('~').Trim('/');

    [Fact]
    public void EveryProtectedEndpoint_IsInTheMatrix()
    {
        // Doc bang route that cua app: endpoint nao can dang nhap ma chua co trong danh sach -> test fail (tranh quen kiem tra)
        var listed = Endpoints.Select(e => $"{e.Method} {e.Route}").ToHashSet();
        var missing = new List<string>();
        foreach (var source in _factory.Services.GetServices<EndpointDataSource>())
        foreach (var endpoint in source.Endpoints.OfType<RouteEndpoint>())
        {
            var meta = endpoint.Metadata;
            if (meta.GetMetadata<IAllowAnonymous>() is not null || meta.GetMetadata<IAuthorizeData>() is null) continue;
            var methods = meta.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? [];
            foreach (var method in methods)
            {
                var key = $"{method} {Normalize(endpoint.RoutePattern.RawText ?? "")}";
                if (!listed.Contains(key)) missing.Add(key);
            }
        }
        Assert.True(missing.Count == 0, "Endpoint chưa có trong ma trận phân quyền:\n" + string.Join("\n", missing));
    }

    [Fact]
    public async Task EveryEndpoint_Anonymous401_WrongRole403()
    {
        var tokens = new Dictionary<string, string>
        {
            ["Customer"] = (await _flow.UserAsync("Customer")).Token,
            ["Worker"] = (await _flow.UserAsync("Worker")).Token,
            ["Admin"] = await AdminTokenAsync(_factory, _client)
        };

        var failures = new List<string>();
        foreach (var (method, route, role) in Endpoints)
        {
            var url = "/" + route.Replace("{id:int}", "1");

            var anon = await SendAsync(method, url, null);
            if (anon.StatusCode != HttpStatusCode.Unauthorized)
                failures.Add($"{method} {url} chưa đăng nhập: {(int)anon.StatusCode} (cần 401)");

            if (role == AnyRole) continue;
            foreach (var (otherRole, token) in tokens.Where(t => t.Key != role))
            {
                var res = await SendAsync(method, url, token);
                if (res.StatusCode != HttpStatusCode.Forbidden)
                    failures.Add($"{method} {url} với {otherRole}: {(int)res.StatusCode} (cần 403)");
                else if (await res.ReadCodeAsync() != "AUTH_FORBIDDEN")
                    failures.Add($"{method} {url} với {otherRole}: thiếu code AUTH_FORBIDDEN");
            }
        }
        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }

    // Gui kem body rong cho POST/PUT/PATCH (anh: multipart): phan quyen phai chan truoc khi kiem tra du lieu
    private Task<HttpResponseMessage> SendAsync(string method, string url, string? token)
    {
        var req = new HttpRequestMessage(new HttpMethod(method), url).WithBearer(token);
        if (url.EndsWith("/image") && method == "POST")
            req.Content = new MultipartFormDataContent { { new ByteArrayContent([1, 2, 3]), "file", "a.png" } }; // dung kieu de qua buoc chon action
        else if (method is "POST" or "PUT" or "PATCH")
            req.Content = JsonContent.Create(new { });
        return _client.SendAsync(req);
    }

    // ---------- Cung vai tro nhung khong so huu -> 404 ----------

    [Fact]
    public async Task OtherCustomer_GetsNotFound_OnEveryBookingEndpoint()
    {
        var (owner, _) = await _flow.UserAsync("Customer");
        var (stranger, _) = await _flow.UserAsync("Customer");
        var admin = await AdminTokenAsync(_factory, _client);
        var serviceId = await _flow.ServiceAsync();
        var id = await _flow.BookingAsync(owner, serviceId, 1, Start(9, daysAhead: 3));

        var attempts = new (HttpMethod Method, string Url, object? Body)[]
        {
            (HttpMethod.Get, $"/api/v1/bookings/{id}", null),
            (HttpMethod.Get, $"/api/v1/bookings/{id}/history", null),
            (HttpMethod.Patch, $"/api/v1/bookings/{id}/cancel", new { reason = "Không phải đơn của tôi" }),
            (HttpMethod.Post, $"/api/v1/bookings/{id}/review", new { rating = 1 }),
        };
        foreach (var (method, url, body) in attempts)
            Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(method, url, stranger, body)).StatusCode);

        // Danh sach cua nguoi la khong co don nay
        var list = await (await _client.SendAsync(HttpMethod.Get, "/api/v1/bookings?pageSize=50", stranger)).ReadJsonAsync();
        Assert.DoesNotContain(list.GetProperty("items").EnumerateArray(), i => i.GetProperty("id").GetInt32() == id);

        // Chu don va Admin van xem duoc; don khong bi doi
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(HttpMethod.Get, $"/api/v1/bookings/{id}", owner)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(HttpMethod.Get, $"/api/v1/admin/bookings/{id}", admin)).StatusCode);
        var status = await _factory.WithDbAsync(db => db.Bookings.Where(b => b.Id == id).Select(b => b.Status).SingleAsync());
        Assert.Equal(BookingStatus.Pending, status);
    }

    [Fact]
    public async Task OtherWorker_GetsNotFound_OnEveryJobEndpoint()
    {
        var (customer, _) = await _flow.UserAsync("Customer");
        var (owner, _) = await _flow.ApprovedWorkerAsync(12);
        var (stranger, _) = await _flow.ApprovedWorkerAsync(12);
        var (outsider, _) = await _flow.ApprovedWorkerAsync(11);
        var serviceId = await _flow.ServiceAsync();
        var id = await _flow.BookingAsync(customer, serviceId, 12, Start(9, daysAhead: 3));
        var other = await _flow.BookingAsync(customer, serviceId, 12, Start(15, daysAhead: 3));
        await _flow.AcceptAsync(owner, id);
        await _flow.MoveStartAsync(id, DateTime.UtcNow.AddMinutes(10)); // de "start" khong bi chan vi gio

        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(HttpMethod.Get, $"{MyJobsUrl}/{id}", stranger)).StatusCode);
        foreach (var action in new[] { "start", "complete", "paid", "release" })
            Assert.Equal(HttpStatusCode.NotFound, (await _flow.ActAsync(stranger, id, action)).StatusCode);

        // Nhan viec ngoai khu vuc -> 404 (khong tiet lo don co ton tai)
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.SendAsync(HttpMethod.Post, $"/api/v1/jobs/{other}/accept", outsider)).StatusCode);

        var list = await (await _client.SendAsync(HttpMethod.Get, $"{MyJobsUrl}?pageSize=50", stranger)).ReadJsonAsync();
        Assert.Equal(0, list.GetProperty("total").GetInt32());
        var saved = await _factory.WithDbAsync(db => db.Bookings.AsNoTracking().SingleAsync(b => b.Id == id));
        Assert.Equal(BookingStatus.Confirmed, saved.Status);
    }
}
