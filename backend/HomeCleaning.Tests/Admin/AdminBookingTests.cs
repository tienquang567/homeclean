using System.Net;
using HomeCleaning.Core.Enums;
using HomeCleaning.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static HomeCleaning.Tests.Infrastructure.BookingFlow;
using static HomeCleaning.Tests.Infrastructure.TestHelpers;

namespace HomeCleaning.Tests.Admin;

/// <summary>BK-09 Admin xem moi don + huy cuong che, AD-5 huy khong ly do (S7, D51).</summary>
[Collection("api")]
public class AdminBookingTests
{
    private const string Url = "/api/v1/admin/bookings";

    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;
    private readonly BookingFlow _flow;

    public AdminBookingTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _flow = new BookingFlow(factory, _client);
    }

    private Task<HttpResponseMessage> CancelAsync(string admin, int id, object body) =>
        _client.SendAsync(HttpMethod.Patch, $"{Url}/{id}/cancel", admin, body);

    [Fact]
    public async Task BK09_AdminSeesAnyBooking_WithFilters()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var (customer, customerId) = await _flow.UserAsync("Customer");
        var (worker, workerId) = await _flow.ApprovedWorkerAsync(5);
        var serviceId = await _flow.ServiceAsync();
        var pending = await _flow.BookingAsync(customer, serviceId, 5, Start(9, daysAhead: 4));
        var confirmed = await _flow.BookingAsync(customer, serviceId, 5, Start(15, daysAhead: 4));
        await _flow.AcceptAsync(worker, confirmed);

        var mine = await (await _client.SendAsync(HttpMethod.Get, $"{Url}?customerId={customerId}", admin)).ReadJsonAsync();
        var ids = mine.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt32()).ToArray();
        Assert.Equal(new[] { confirmed, pending }, ids); // moi dat truoc

        var byWorker = await (await _client.SendAsync(HttpMethod.Get, $"{Url}?workerId={workerId}", admin)).ReadJsonAsync();
        var row = Assert.Single(byWorker.GetProperty("items").EnumerateArray());
        Assert.Equal("Nguyễn Văn Test", row.GetProperty("workerName").GetString());

        var onlyPending = await (await _client.SendAsync(HttpMethod.Get, $"{Url}?customerId={customerId}&status=Pending", admin)).ReadJsonAsync();
        Assert.Equal(pending, Assert.Single(onlyPending.GetProperty("items").EnumerateArray()).GetProperty("id").GetInt32());

        var code = await _factory.WithDbAsync(db => db.Bookings.Where(b => b.Id == pending).Select(b => b.BookingCode).SingleAsync());
        var byCode = await (await _client.SendAsync(HttpMethod.Get, $"{Url}?q={code}", admin)).ReadJsonAsync();
        Assert.Equal(pending, Assert.Single(byCode.GetProperty("items").EnumerateArray()).GetProperty("id").GetInt32());

        // Chi tiet: du thong tin lien he + lich su, co the huy
        var detail = await (await _client.SendAsync(HttpMethod.Get, $"{Url}/{confirmed}", admin)).ReadJsonAsync();
        Assert.Equal("Số 9 phố Thử", detail.GetProperty("addressDetail").GetString());
        Assert.Equal("0988111222", detail.GetProperty("contactPhone").GetString());
        Assert.Equal(ValidPhone, detail.GetProperty("workerPhone").GetString());
        Assert.True(detail.GetProperty("canCancel").GetBoolean());
        Assert.Equal(2, detail.GetProperty("history").GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(HttpMethod.Get, $"{Url}/999999", admin)).StatusCode);
    }

    [Fact]
    public async Task BK09_AdminCancelsPendingAndConfirmed_EvenLessThan4h()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var (customer, _) = await _flow.UserAsync("Customer");
        var (worker, _) = await _flow.ApprovedWorkerAsync(6);
        var serviceId = await _flow.ServiceAsync();
        var pending = await _flow.BookingAsync(customer, serviceId, 6, Start(9, daysAhead: 5));
        var confirmed = await _flow.BookingAsync(customer, serviceId, 6, Start(15, daysAhead: 5));
        await _flow.AcceptAsync(worker, confirmed);
        await _flow.MoveStartAsync(confirmed, DateTime.UtcNow.AddHours(2)); // khach khong tu huy duoc nua

        var res = await CancelAsync(admin, pending, new { reason = "Khách gọi điện nhờ huỷ" });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.ReadJsonAsync();
        Assert.Equal("Cancelled", body.GetProperty("status").GetString());
        Assert.Equal("Admin", body.GetProperty("cancelledBy").GetString());
        Assert.False(body.GetProperty("canCancel").GetBoolean());

        Assert.Equal(HttpStatusCode.OK, (await CancelAsync(admin, confirmed, new { reason = "Nhân viên báo ốm đột xuất" })).StatusCode);

        // Khach + nhan vien thay don bi huy boi Admin, kem ly do
        var forCustomer = await (await _client.SendAsync(HttpMethod.Get, $"/api/v1/bookings/{confirmed}", customer)).ReadJsonAsync();
        Assert.Equal("Cancelled", forCustomer.GetProperty("status").GetString());
        Assert.Equal("Admin", forCustomer.GetProperty("cancelledBy").GetString());
        Assert.Equal("Nhân viên báo ốm đột xuất", forCustomer.GetProperty("cancelReason").GetString());
        Assert.Equal("Admin", forCustomer.GetProperty("history").EnumerateArray().Last().GetProperty("changedByRole").GetString());
        var forWorker = await (await _client.SendAsync(HttpMethod.Get, $"{MyJobsUrl}/{confirmed}", worker)).ReadJsonAsync();
        Assert.Equal("Cancelled", forWorker.GetProperty("status").GetString());

        // Lan 2 -> sai trang thai
        Assert.Equal("BOOKING_INVALID_TRANSITION",
            await (await CancelAsync(admin, pending, new { reason = "Huỷ lần nữa" })).ReadCodeAsync());
    }

    [Fact]
    public async Task BK09_CannotCancelInProgressOrCompleted()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var (customer, _) = await _flow.UserAsync("Customer");
        var (worker, _) = await _flow.ApprovedWorkerAsync(7);
        var serviceId = await _flow.ServiceAsync();
        var completed = await _flow.CompletedBookingAsync(customer, worker, serviceId, 7, daysAhead: 6);
        var inProgress = await _flow.BookingAsync(customer, serviceId, 7, Start(9, daysAhead: 7));
        await _flow.AcceptAsync(worker, inProgress);
        await _flow.MoveStartAsync(inProgress, DateTime.UtcNow.AddMinutes(10));
        Assert.Equal(HttpStatusCode.OK, (await _flow.ActAsync(worker, inProgress, "start")).StatusCode);

        foreach (var id in new[] { inProgress, completed })
        {
            var res = await CancelAsync(admin, id, new { reason = "Thử huỷ cưỡng chế" });
            Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
            Assert.Equal("BOOKING_INVALID_TRANSITION", await res.ReadCodeAsync());
        }
        var statuses = await _factory.WithDbAsync(db => db.Bookings.Where(b => b.Id == inProgress || b.Id == completed)
            .Select(b => b.Status).ToListAsync());
        Assert.DoesNotContain(BookingStatus.Cancelled, statuses);
    }

    // ---------- AD-5: huy khong ly do ----------

    [Fact]
    public async Task AD5_CancelWithoutReason_Is400()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var (customer, _) = await _flow.UserAsync("Customer");
        var serviceId = await _flow.ServiceAsync();
        var id = await _flow.BookingAsync(customer, serviceId, 8, Start(9, daysAhead: 4));

        foreach (var body in new object[] { new { }, new { reason = "" }, new { reason = "abc" }, new { reason = new string('x', 501) } })
        {
            var res = await CancelAsync(admin, id, body);
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
            Assert.Equal("VALIDATION_FAILED", await res.ReadCodeAsync());
        }
        // Khong gui body: ASP.NET tra 415 (thieu Content-Type) - van bi chan, don khong doi
        var noBody = await _client.SendAsync(HttpMethod.Patch, $"{Url}/{id}/cancel", admin);
        Assert.Contains(noBody.StatusCode, new[] { HttpStatusCode.BadRequest, HttpStatusCode.UnsupportedMediaType });
        var status = await _factory.WithDbAsync(db => db.Bookings.Where(b => b.Id == id).Select(b => b.Status).SingleAsync());
        Assert.Equal(BookingStatus.Pending, status);
    }
}
