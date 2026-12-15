using System.Net;
using System.Text.Json;
using HomeCleaning.Application.Common;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using HomeCleaning.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static HomeCleaning.Tests.Infrastructure.TestHelpers;

namespace HomeCleaning.Tests.Location;

/// <summary>Gioi han no vi, vi tri, goi y gan nhat (D57). Moi test dung khu vuc rieng hoac chi xet don/nhan vien cua minh.</summary>
[Collection("api")]
public class LocationTests
{
    private const double HomeLat = 21.0000, HomeLng = 105.8000;

    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;
    private readonly BookingFlow _flow;

    public LocationTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _flow = new BookingFlow(factory, _client);
    }

    private async Task<JsonElement> GetAsync(string url, string token)
    {
        var res = await _client.SendAsync(HttpMethod.Get, url, token);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return await res.ReadJsonAsync();
    }

    private Task PinWorkerAsync(int workerId, double lat, double lng) => _factory.WithDbAsync(async db =>
    {
        var p = await db.WorkerProfiles.SingleAsync(w => w.UserId == workerId);
        (p.BaseLatitude, p.BaseLongitude) = (lat, lng);
        await db.SaveChangesAsync();
    });

    /// <summary>Dua so du vi ve dung "balance" bang mot yeu cau da duyet.</summary>
    private Task SetBalanceAsync(int workerId, decimal balance) => _factory.WithDbAsync(async db =>
    {
        var current = await db.WalletTransactions.Where(t => t.WorkerId == workerId).SumAsync(t => t.Amount);
        var type = balance >= current ? WalletRequestType.Deposit : WalletRequestType.Withdrawal;
        var request = new WalletRequest
        {
            WorkerId = workerId, Type = type, Amount = Math.Abs(balance - current), BankInfo = "Test",
            Status = WalletRequestStatus.Approved, CreatedAt = DateTime.UtcNow, ProcessedAt = DateTime.UtcNow
        };
        db.WalletTransactions.Add(HomeCleaning.Application.Wallet.WalletRules.FromRequest(request, DateTime.UtcNow));
        await db.SaveChangesAsync();
    });

    private Task<HttpResponseMessage> PostBookingAsync(string token, int serviceId, int districtId, string start, double? lat, double? lng) =>
        _client.SendAsync(HttpMethod.Post, "/api/v1/bookings", token, new
        {
            serviceId, districtId, scheduledStart = start, quantity = 2, addressDetail = "Số 9 phố Thử",
            contactName = "Khách D57", contactPhone = "0988111222", paymentMethod = "Cash", latitude = lat, longitude = lng
        });

    private async Task<int> BookAsync(string token, int serviceId, int districtId, string start, double? lat, double? lng)
    {
        var res = await PostBookingAsync(token, serviceId, districtId, start, lat, lng);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.ReadJsonAsync()).GetProperty("id").GetInt32();
    }

    private static async Task AssertErrorAsync(HttpResponseMessage res, HttpStatusCode status, string code)
    {
        Assert.Equal(status, res.StatusCode);
        Assert.Equal(code, await res.ReadCodeAsync());
    }

    // ---------- Tinh khoang cach ----------

    [Fact]
    public void Distance_KnownPoints()
    {
        Assert.Equal(0, GeoRules.DistanceKm(21, 105.8, 21, 105.8));
        Assert.Equal(1.1, GeoRules.DistanceKm(21, 105.8, 21.01, 105.8));   // 0,01 do vi tuyen = 1,11 km
        Assert.Equal(10.4, GeoRules.DistanceKm(21, 105.8, 21, 105.9));     // 0,1 do kinh tuyen o vi do 21
        Assert.Null(GeoRules.DistanceKm(null, null, 21, 105.8));
    }

    [Fact]
    public void Blur_MovesPointAtMost400m()
    {
        for (var i = 0; i < 200; i++)
        {
            var (lat, lng) = (21 + i * 0.00037, 105.8 + i * 0.00053);
            Assert.True(GeoRules.DistanceKm(lat, lng, GeoRules.Blur(lat), GeoRules.Blur(lng)) <= 0.4);
        }
    }

    // ---------- Gioi han no ----------

    [Theory]
    [InlineData(-999_999, false)]
    [InlineData(-1_000_000, true)]
    public async Task Accept_BlockedOnlyWhenDebtReachesLimit(int balance, bool blocked)
    {
        var (customer, _) = await _flow.UserAsync("Customer");
        var (worker, id) = await _flow.ApprovedWorkerAsync(9);
        var booking = await _flow.BookingAsync(customer, await _flow.ServiceAsync(), 9, BookingFlow.Start(9));
        await SetBalanceAsync(id, balance);

        var wallet = await GetAsync("/api/v1/workers/me/wallet", worker);
        Assert.Equal(1_000_000, wallet.GetProperty("maxDebt").GetDecimal());
        Assert.Equal(blocked, wallet.GetProperty("reachedDebtLimit").GetBoolean());

        var res = await _client.SendAsync(HttpMethod.Post, $"/api/v1/jobs/{booking}/accept", worker);
        if (!blocked)
        {
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            return;
        }
        await AssertErrorAsync(res, HttpStatusCode.Conflict, "WALLET_DEBT_LIMIT");
        await GetAsync("/api/v1/jobs", worker); // van xem duoc viec moi

        await SetBalanceAsync(id, -900_000); // nap tien xong
        await _flow.AcceptAsync(worker, booking);
    }

    [Fact]
    public async Task DebtLimit_DoesNotStopAcceptedJob()
    {
        var (customer, _) = await _flow.UserAsync("Customer");
        var (worker, id) = await _flow.ApprovedWorkerAsync(9);
        var booking = await _flow.BookingAsync(customer, await _flow.ServiceAsync(), 9, BookingFlow.Start(14));
        await _flow.AcceptAsync(worker, booking);
        await SetBalanceAsync(id, -2_000_000);
        await _flow.MoveStartAsync(booking, DateTime.UtcNow.AddMinutes(10));
        Assert.Equal(HttpStatusCode.OK, (await _flow.ActAsync(worker, booking, "start")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _flow.ActAsync(worker, booking, "complete")).StatusCode);
    }

    // ---------- Ghim vi tri ----------

    [Theory]
    [InlineData(21.0, null)]        // thieu mot nua
    [InlineData(10.77, 106.70)]     // TP HCM
    [InlineData(105.8, 21.0)]       // dao nguoc
    public async Task Booking_InvalidLocation_Returns400(double? lat, double? lng)
    {
        var (customer, _) = await _flow.UserAsync("Customer");
        var res = await PostBookingAsync(customer, await _flow.ServiceAsync(), 1, BookingFlow.Start(9), lat, lng);
        await AssertErrorAsync(res, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
    }

    [Fact]
    public async Task WorkerProfile_SavesAndClearsBase()
    {
        var (worker, _) = await _flow.ApprovedWorkerAsync(1);
        object Body(double? lat, double? lng) => new
        {
            introduction = "Nhân viên test, cẩn thận và đúng giờ.", experienceYears = 1, districtIds = new[] { 1 },
            baseLatitude = lat, baseLongitude = lng
        };
        const string url = "/api/v1/workers/me/profile";
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(HttpMethod.Put, url, worker, Body(HomeLat, HomeLng))).StatusCode);
        Assert.Equal(HomeLat, (await GetAsync(url, worker)).GetProperty("baseLatitude").GetDouble());

        await AssertErrorAsync(await _client.SendAsync(HttpMethod.Put, url, worker, Body(HomeLat, null)), HttpStatusCode.BadRequest, "VALIDATION_FAILED");

        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(HttpMethod.Put, url, worker, Body(null, null))).StatusCode);
        Assert.Equal(JsonValueKind.Null, (await GetAsync(url, worker)).GetProperty("baseLatitude").ValueKind);
    }

    // ---------- Viec moi: gan truoc, khong lo vi tri dung ----------

    [Fact]
    public async Task Jobs_SortedByDistance_LocationBlurredUntilAccepted()
    {
        const int district = 10;
        const double farLat = 21.0512, farLng = 105.8013, nearLat = 21.0112, nearLng = 105.8013;
        var (customer, _) = await _flow.UserAsync("Customer");
        var service = await _flow.ServiceAsync();
        var noPin = await BookAsync(customer, service, district, BookingFlow.Start(7), null, null);
        var far = await BookAsync(customer, service, district, BookingFlow.Start(9), farLat, farLng);
        var near = await BookAsync(customer, service, district, BookingFlow.Start(14), nearLat, nearLng);
        var mine = new[] { noPin, far, near };

        var (worker, workerId) = await _flow.ApprovedWorkerAsync(district);
        async Task<List<JsonElement>> Jobs(string sort = "") =>
            (await GetAsync($"/api/v1/jobs?pageSize=50{sort}", worker)).GetProperty("items").EnumerateArray()
            .Where(j => mine.Contains(j.GetProperty("id").GetInt32())).ToList();
        int[] Ids(List<JsonElement> jobs) => jobs.Select(j => j.GetProperty("id").GetInt32()).ToArray();

        // Chua ghim noi xuat phat: theo gio hen, khong co khoang cach
        var before = await Jobs();
        Assert.Equal([noPin, far, near], Ids(before));
        Assert.All(before, j => Assert.Equal(JsonValueKind.Null, j.GetProperty("distanceKm").ValueKind));

        await PinWorkerAsync(workerId, HomeLat, HomeLng);
        var jobs = await Jobs();
        Assert.Equal([near, far, noPin], Ids(jobs));
        Assert.Equal([noPin, far, near], Ids(await Jobs("&sort=Time")));

        Assert.InRange(jobs[0].GetProperty("distanceKm").GetDouble(), 0.8, 1.6);
        Assert.Equal(21.010, jobs[0].GetProperty("approxLatitude").GetDouble(), 6);
        Assert.Equal(105.800, jobs[0].GetProperty("approxLongitude").GetDouble(), 6);
        Assert.DoesNotContain("21.0112", jobs[0].GetRawText());
        Assert.DoesNotContain("105.8013", jobs[0].GetRawText());

        await _flow.AcceptAsync(worker, near);
        var detail = await GetAsync($"{BookingFlow.MyJobsUrl}/{near}", worker);
        Assert.Equal(nearLat, detail.GetProperty("latitude").GetDouble());

        // Khach huy -> an vi tri nhu dia chi
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(HttpMethod.Patch, $"/api/v1/bookings/{near}/cancel", customer, new { })).StatusCode);
        detail = await GetAsync($"{BookingFlow.MyJobsUrl}/{near}", worker);
        Assert.Equal(JsonValueKind.Null, detail.GetProperty("latitude").ValueKind);
    }

    // ---------- Goi y nhan vien gan nhat ----------

    [Fact]
    public async Task NearestWorkers_OnlyEligible_NearestFirst()
    {
        const int district = 11;
        // Don dep nhan vien cua cac test khac o khu vuc nay de dem dung
        await _factory.WithDbAsync(db => db.WorkerAreas.Where(a => a.DistrictId == district).ExecuteDeleteAsync());

        var (customer, _) = await _flow.UserAsync("Customer");
        var service = await _flow.ServiceAsync();
        var (_, near) = await _flow.ApprovedWorkerAsync(district);
        var (_, far) = await _flow.ApprovedWorkerAsync(district);
        var (_, noPin) = await _flow.ApprovedWorkerAsync(district);
        var (busyToken, busy) = await _flow.ApprovedWorkerAsync(district);
        var (_, inDebt) = await _flow.ApprovedWorkerAsync(district);
        var (_, suspended) = await _flow.ApprovedWorkerAsync(district);
        var (_, otherDistrict) = await _flow.ApprovedWorkerAsync(12);
        await PinWorkerAsync(near, 21.0100, HomeLng);
        await PinWorkerAsync(far, 21.1000, HomeLng);
        foreach (var id in new[] { busy, inDebt, suspended, otherDistrict }) await PinWorkerAsync(id, HomeLat, HomeLng);
        await SetBalanceAsync(inDebt, -1_000_000);
        await _factory.WithDbAsync(db => db.WorkerProfiles.Where(w => w.UserId == suspended)
            .ExecuteUpdateAsync(s => s.SetProperty(w => w.ApprovalStatus, WorkerApprovalStatus.Suspended)));
        await _flow.AcceptAsync(busyToken, await _flow.BookingAsync(customer, service, district, BookingFlow.Start(9)));

        var booking = await BookAsync(customer, service, district, BookingFlow.Start(10), HomeLat, HomeLng);
        var admin = await AdminTokenAsync(_factory, _client);
        var list = (await GetAsync($"/api/v1/admin/bookings/{booking}/nearest-workers", admin)).EnumerateArray().ToList();
        Assert.Equal([near, far, noPin], list.Select(w => w.GetProperty("userId").GetInt32()));
        Assert.Equal(1.1, list[0].GetProperty("distanceKm").GetDouble());
        Assert.Equal(JsonValueKind.Null, list[2].GetProperty("distanceKm").ValueKind);

        // Khach: chi co so luong (khong xet trung gio vi chua chon gio), khong co ten / SDT / toa do
        var lat = HomeLat.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var lng = HomeLng.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var nearby = await GetAsync($"/api/v1/bookings/nearby-workers?districtId={district}&latitude={lat}&longitude={lng}", customer);
        Assert.Equal(4, nearby.GetProperty("inDistrict").GetInt32());   // near, far, noPin, busy
        Assert.Equal(2, nearby.GetProperty("withinRadius").GetInt32()); // near, busy
        Assert.Equal(["inDistrict", "nearestKm", "radiusKm", "withinRadius"], nearby.EnumerateObject().Select(p => p.Name).Order());

        // Don da co nguoi nhan thi khong goi y nua
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(HttpMethod.Patch, $"/api/v1/bookings/{booking}/cancel", customer, new { })).StatusCode);
        Assert.Equal(0, (await GetAsync($"/api/v1/admin/bookings/{booking}/nearest-workers", admin)).GetArrayLength());
    }

    [Fact]
    public async Task NearbyWorkers_MissingPin_Returns400()
    {
        var (customer, _) = await _flow.UserAsync("Customer");
        await AssertErrorAsync(await _client.SendAsync(HttpMethod.Get, "/api/v1/bookings/nearby-workers?districtId=1", customer),
            HttpStatusCode.BadRequest, "VALIDATION_FAILED");
    }
}
