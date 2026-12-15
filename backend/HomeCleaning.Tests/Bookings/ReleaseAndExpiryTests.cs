using System.Net;
using System.Text.Json;
using HomeCleaning.Application.Bookings;
using HomeCleaning.Core.Enums;
using HomeCleaning.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static HomeCleaning.Tests.Infrastructure.BookingFlow;
using static HomeCleaning.Tests.Infrastructure.TestHelpers;

namespace HomeCleaning.Tests.Bookings;

/// <summary>AC WK-6 (bo nhan, D46) va BK-8 (job het han, D47) - S6.</summary>
[Collection("api")]
public class ReleaseAndExpiryTests
{
    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;
    private readonly BookingFlow _flow;

    public ReleaseAndExpiryTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _flow = new BookingFlow(factory, _client);
    }

    private async Task<int[]> BoardIdsAsync(string token)
    {
        var res = await _client.SendAsync(HttpMethod.Get, "/api/v1/jobs?pageSize=50", token);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.ReadJsonAsync()).GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt32()).ToArray();
    }

    // ---------- WK-6: bo nhan ----------

    [Fact]
    public async Task WK6_Release_AtLeast4hBefore_GoesBackToPending()
    {
        var (customer, _) = await _flow.UserAsync("Customer");
        var serviceId = await _flow.ServiceAsync();
        var (worker, workerId) = await _flow.ApprovedWorkerAsync(3);
        var (other, _) = await _flow.ApprovedWorkerAsync(3);
        var id = await _flow.BookingAsync(customer, serviceId, 3, Start(9, daysAhead: 3));
        await _flow.AcceptAsync(worker, id);

        var detail = await (await _client.SendAsync(HttpMethod.Get, $"{MyJobsUrl}/{id}", worker)).ReadJsonAsync();
        Assert.True(detail.GetProperty("canRelease").GetBoolean());

        var countBefore = await _factory.WithDbAsync(db =>
            db.WorkerProfiles.Where(w => w.UserId == workerId).Select(w => w.CancelledByWorkerCount).SingleAsync());
        var before = DateTime.UtcNow;
        var res = await _flow.ActAsync(worker, id, "release", new { reason = "Bị ốm" });
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);

        var saved = await _factory.WithDbAsync(db => db.Bookings.AsNoTracking().SingleAsync(b => b.Id == id));
        Assert.Equal(BookingStatus.Pending, saved.Status);
        Assert.Null(saved.WorkerId);
        Assert.Null(saved.AcceptedAt);
        // Han cho nhan moi = min(now + 24h, gio hen - 1h); gio hen con ~3 ngay nen = now + 24h
        Assert.InRange(saved.ExpiresAt, before.AddHours(24).AddMinutes(-1), DateTime.UtcNow.AddHours(24).AddMinutes(1));
        var countAfter = await _factory.WithDbAsync(db =>
            db.WorkerProfiles.Where(w => w.UserId == workerId).Select(w => w.CancelledByWorkerCount).SingleAsync());
        Assert.Equal(countBefore + 1, countAfter);

        var last = await _factory.WithDbAsync(db => db.BookingStatusHistories.AsNoTracking()
            .Where(h => h.BookingId == id).OrderByDescending(h => h.Id).FirstAsync());
        Assert.Equal(BookingStatus.Confirmed, last.OldStatus);
        Assert.Equal(BookingStatus.Pending, last.NewStatus);
        Assert.Equal(workerId, last.ChangedByUserId);
        Assert.Contains("Bị ốm", last.Note);

        // Viec khong con la cua minh; khach thay don dang tim nhan vien, khong con thong tin nhan vien
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(HttpMethod.Get, $"{MyJobsUrl}/{id}", worker)).StatusCode);
        var forCustomer = await (await _client.SendAsync(HttpMethod.Get, $"/api/v1/bookings/{id}", customer)).ReadJsonAsync();
        Assert.Equal("Pending", forCustomer.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, forCustomer.GetProperty("worker").ValueKind);

        // Quay lai danh sach viec moi; nguoi khac nhan duoc
        Assert.Contains(id, await BoardIdsAsync(other));
        await _flow.AcceptAsync(other, id);
    }

    [Fact]
    public async Task WK6_Release_WithoutBody_AndSameWorkerCanTakeItAgain()
    {
        var (customer, _) = await _flow.UserAsync("Customer");
        var serviceId = await _flow.ServiceAsync();
        var (worker, _) = await _flow.ApprovedWorkerAsync(8);
        var id = await _flow.BookingAsync(customer, serviceId, 8, Start(14, daysAhead: 3));
        await _flow.AcceptAsync(worker, id);

        Assert.Equal(HttpStatusCode.NoContent, (await _flow.ActAsync(worker, id, "release")).StatusCode);
        var note = await _factory.WithDbAsync(db => db.BookingStatusHistories
            .Where(h => h.BookingId == id).OrderByDescending(h => h.Id).Select(h => h.Note).FirstAsync());
        Assert.Equal("Nhân viên bỏ nhận", note);
        await _flow.AcceptAsync(worker, id);
    }

    [Fact]
    public async Task WK6_Release_LessThan4h_IsTooLate_AndInProgressIsInvalid()
    {
        var (customer, _) = await _flow.UserAsync("Customer");
        var serviceId = await _flow.ServiceAsync();
        var (worker, _) = await _flow.ApprovedWorkerAsync(2);
        var id = await _flow.BookingAsync(customer, serviceId, 2, Start(9, daysAhead: 4));
        await _flow.AcceptAsync(worker, id);

        await _flow.MoveStartAsync(id, DateTime.UtcNow.AddHours(3).AddMinutes(50)); // con < 4h
        var detail = await (await _client.SendAsync(HttpMethod.Get, $"{MyJobsUrl}/{id}", worker)).ReadJsonAsync();
        Assert.False(detail.GetProperty("canRelease").GetBoolean());

        var late = await _flow.ActAsync(worker, id, "release");
        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
        Assert.Equal("BOOKING_CANCEL_TOO_LATE", await late.ReadCodeAsync());
        var status = await _factory.WithDbAsync(db => db.Bookings.Where(b => b.Id == id).Select(b => b.Status).SingleAsync());
        Assert.Equal(BookingStatus.Confirmed, status);

        await _flow.MoveStartAsync(id, DateTime.UtcNow.AddMinutes(10));
        Assert.Equal(HttpStatusCode.OK, (await _flow.ActAsync(worker, id, "start")).StatusCode);
        Assert.Equal("BOOKING_INVALID_TRANSITION", await (await _flow.ActAsync(worker, id, "release")).ReadCodeAsync());
    }

    [Fact]
    public async Task WK7_ReleaseOtherWorkersJob_Is404()
    {
        var (customer, _) = await _flow.UserAsync("Customer");
        var serviceId = await _flow.ServiceAsync();
        var (owner, _) = await _flow.ApprovedWorkerAsync(9);
        var (stranger, _) = await _flow.ApprovedWorkerAsync(9);
        var id = await _flow.BookingAsync(customer, serviceId, 9, Start(9, daysAhead: 5));
        await _flow.AcceptAsync(owner, id);

        Assert.Equal(HttpStatusCode.NotFound, (await _flow.ActAsync(stranger, id, "release")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await _client.SendAsync(HttpMethod.Patch, $"{MyJobsUrl}/{id}/release", customer)).StatusCode);
        var saved = await _factory.WithDbAsync(db => db.Bookings.AsNoTracking().SingleAsync(b => b.Id == id));
        Assert.Equal(BookingStatus.Confirmed, saved.Status);
    }

    // ---------- BK-8: job het han ----------

    private async Task<int> RunExpiryJobAsync()
    {
        using var scope = _factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<BookingExpiryService>().ExpireDueAsync(CancellationToken.None);
    }

    private Task SetExpiresAtAsync(int id, DateTime expiresAt) => _factory.WithDbAsync(async db =>
    {
        var b = await db.Bookings.SingleAsync(x => x.Id == id);
        b.ExpiresAt = expiresAt;
        await db.SaveChangesAsync();
    });

    [Fact]
    public async Task BK8_ExpiryJob_ExpiresOnlyOverduePending()
    {
        var (customer, _) = await _flow.UserAsync("Customer");
        var serviceId = await _flow.ServiceAsync();
        var (worker, _) = await _flow.ApprovedWorkerAsync(11);
        var overdue = await _flow.BookingAsync(customer, serviceId, 11, Start(8, daysAhead: 6));
        var notDue = await _flow.BookingAsync(customer, serviceId, 11, Start(12, daysAhead: 6));
        var accepted = await _flow.BookingAsync(customer, serviceId, 11, Start(16, daysAhead: 6));
        await _flow.AcceptAsync(worker, accepted);
        await SetExpiresAtAsync(overdue, DateTime.UtcNow.AddMinutes(-1));
        await SetExpiresAtAsync(accepted, DateTime.UtcNow.AddMinutes(-1)); // da co nguoi nhan -> khong dong vao

        Assert.True(await RunExpiryJobAsync() >= 1);

        var statuses = await _factory.WithDbAsync(db => db.Bookings
            .Where(b => b.Id == overdue || b.Id == notDue || b.Id == accepted)
            .ToDictionaryAsync(b => b.Id, b => b.Status));
        Assert.Equal(BookingStatus.Expired, statuses[overdue]);
        Assert.Equal(BookingStatus.Pending, statuses[notDue]);
        Assert.Equal(BookingStatus.Confirmed, statuses[accepted]);

        var rows = await _factory.WithDbAsync(db => db.BookingStatusHistories.AsNoTracking()
            .Where(h => h.BookingId == overdue && h.NewStatus == BookingStatus.Expired).ToListAsync());
        var row = Assert.Single(rows);
        Assert.Equal(BookingStatus.Pending, row.OldStatus);
        Assert.Null(row.ChangedByUserId); // He thong

        // Chay lai khong ghi them lich su
        await RunExpiryJobAsync();
        Assert.Equal(1, await _factory.WithDbAsync(db =>
            db.BookingStatusHistories.CountAsync(h => h.BookingId == overdue && h.NewStatus == BookingStatus.Expired)));

        // Khach thay "Expired", nguoi doi = he thong, khong huy duoc nua
        var forCustomer = await (await _client.SendAsync(HttpMethod.Get, $"/api/v1/bookings/{overdue}", customer)).ReadJsonAsync();
        Assert.Equal("Expired", forCustomer.GetProperty("status").GetString());
        Assert.False(forCustomer.GetProperty("canCancel").GetBoolean());
        var lastHistory = forCustomer.GetProperty("history").EnumerateArray().Last();
        Assert.Equal(JsonValueKind.Null, lastHistory.GetProperty("changedByRole").ValueKind);
        Assert.Equal("BOOKING_INVALID_TRANSITION",
            await (await _client.SendAsync(HttpMethod.Patch, $"/api/v1/bookings/{overdue}/cancel", customer, new { })).ReadCodeAsync());
    }
}
