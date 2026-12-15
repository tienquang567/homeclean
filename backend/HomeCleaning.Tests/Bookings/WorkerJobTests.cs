using System.Net;
using System.Text.Json;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using HomeCleaning.Infrastructure.Data;
using HomeCleaning.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static HomeCleaning.Tests.Infrastructure.TestHelpers;

namespace HomeCleaning.Tests.Bookings;

/// <summary>AC WK-1 ... WK-5, WK-7 ... WK-10 (S5): viec moi, nhan viec, viec cua toi (D43-D45).</summary>
[Collection("api")]
public class WorkerJobTests
{
    private const string JobsUrl = "/api/v1/jobs";
    private const string MyUrl = "/api/v1/workers/me/bookings";
    private static readonly TimeSpan Vn = TimeSpan.FromHours(7);

    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;

    public WorkerJobTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ---------- helpers ----------

    private static string Start(int hour, int daysAhead = 2, int minute = 0)
    {
        var vnToday = DateTime.SpecifyKind(DateTime.UtcNow.Add(Vn).Date, DateTimeKind.Unspecified);
        return new DateTimeOffset(vnToday.AddDays(daysAhead).AddHours(hour).AddMinutes(minute), Vn).ToString("yyyy-MM-ddTHH:mm:sszzz");
    }

    private async Task<(string Token, int Id)> NewUserAsync(string accountType)
    {
        var email = NewEmail();
        var token = await _client.RegisterAndLoginAsync(accountType, email);
        var id = await _factory.WithDbAsync(db => db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync());
        return (token, id);
    }

    /// <summary>Nhan vien voi trang thai duyet + khu vuc dat thang trong DB.</summary>
    private async Task<(string Token, int Id)> NewWorkerAsync(WorkerApprovalStatus status, params int[] districtIds)
    {
        var (token, id) = await NewUserAsync("Worker");
        await _factory.WithDbAsync(async db =>
        {
            var p = await db.WorkerProfiles.SingleAsync(w => w.UserId == id);
            p.Introduction = "Nhân viên test, cẩn thận và đúng giờ.";
            p.ApprovalStatus = status;
            p.BankInfo = "ACB 123456 - Nhan Vien Test";
            foreach (var d in districtIds) db.WorkerAreas.Add(new WorkerArea { WorkerId = id, DistrictId = d });
            await db.SaveChangesAsync();
        });
        return (token, id);
    }

    private Task<(string Token, int Id)> ApprovedWorkerAsync(params int[] districtIds) =>
        NewWorkerAsync(WorkerApprovalStatus.Approved, districtIds);

    private Task<int> CreateServiceAsync() => _factory.WithDbAsync(async db =>
    {
        var s = new Service
        {
            CategoryId = 1, Name = "Dịch vụ việc " + Guid.NewGuid().ToString("N")[..6], Description = "Mô tả",
            PricingType = PricingType.PerHour, Price = 100_000, DurationMinutes = 60, MinQuantity = 2, MaxQuantity = 8,
            IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        db.Services.Add(s);
        await db.SaveChangesAsync();
        return s.Id;
    });

    /// <summary>Khach tao don 2 gio qua API that, tra ve id.</summary>
    private async Task<int> CreateBookingAsync(string customerToken, int serviceId, int districtId, string start)
    {
        var res = await _client.SendAsync(HttpMethod.Post, "/api/v1/bookings", customerToken, new
        {
            serviceId, districtId, scheduledStart = start, quantity = 2,
            addressDetail = "Số 7 ngõ Bí Mật", contactName = "Khách Hàng Test", contactPhone = "0988777666",
            note = "Gọi trước khi đến", paymentMethod = "Cash"
        });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.ReadJsonAsync()).GetProperty("id").GetInt32();
    }

    private async Task<(string CustomerToken, int ServiceId)> CustomerAndServiceAsync()
    {
        var (token, _) = await NewUserAsync("Customer");
        return (token, await CreateServiceAsync());
    }

    private Task<HttpResponseMessage> AcceptAsync(string token, int id) =>
        _client.SendAsync(HttpMethod.Post, $"{JobsUrl}/{id}/accept", token);

    private Task<HttpResponseMessage> ActAsync(string token, int id, string action) =>
        _client.SendAsync(HttpMethod.Patch, $"{MyUrl}/{id}/{action}", token);

    private async Task<int[]> BoardIdsAsync(string token, string query = "")
    {
        var res = await _client.SendAsync(HttpMethod.Get, $"{JobsUrl}?pageSize=50{query}", token);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.ReadJsonAsync()).GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt32()).ToArray();
    }

    /// <summary>Doi gio hen cua don (gia lap thoi gian troi qua).</summary>
    private Task MoveStartAsync(int bookingId, DateTime startUtc) => _factory.WithDbAsync(async db =>
    {
        var b = await db.Bookings.SingleAsync(x => x.Id == bookingId);
        var length = b.ScheduledEnd - b.ScheduledStart;
        b.ScheduledStart = startUtc;
        b.ScheduledEnd = startUtc + length;
        await db.SaveChangesAsync();
    });

    // ---------- WK-1: chua duoc duyet ----------

    [Theory]
    [InlineData(WorkerApprovalStatus.Pending)]
    [InlineData(WorkerApprovalStatus.Rejected)]
    [InlineData(WorkerApprovalStatus.Suspended)]
    public async Task WK1_NotApprovedWorker_CannotSeeOrAcceptJobs(WorkerApprovalStatus status)
    {
        var (customer, serviceId) = await CustomerAndServiceAsync();
        var (worker, _) = await NewWorkerAsync(status, 6);
        var id = await CreateBookingAsync(customer, serviceId, 6, Start(9));

        var list = await _client.SendAsync(HttpMethod.Get, JobsUrl, worker);
        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal("WORKER_NOT_APPROVED", await list.ReadCodeAsync());

        var accept = await AcceptAsync(worker, id);
        Assert.Equal(HttpStatusCode.Forbidden, accept.StatusCode);
        Assert.Equal("WORKER_NOT_APPROVED", await accept.ReadCodeAsync());
    }

    [Fact]
    public async Task Jobs_RequireWorkerRole()
    {
        var (customer, _) = await NewUserAsync("Customer");
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(HttpMethod.Get, JobsUrl, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(HttpMethod.Get, JobsUrl, customer)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(HttpMethod.Get, MyUrl, customer)).StatusCode);
    }

    // ---------- WK-2: danh sach viec moi ----------

    [Fact]
    public async Task WK2_Board_OnlyMyAreas_NotExpired_NoConflict_NoContact()
    {
        var (customer, serviceId) = await CustomerAndServiceAsync();
        var (worker, _) = await ApprovedWorkerAsync(3, 9);
        var a = await CreateBookingAsync(customer, serviceId, 3, Start(9));          // 09:00-11:00
        var c = await CreateBookingAsync(customer, serviceId, 3, Start(11));         // 11:00-13:00: sat A (< dem 30')
        var e = await CreateBookingAsync(customer, serviceId, 9, Start(9, daysAhead: 3));
        var otherArea = await CreateBookingAsync(customer, serviceId, 4, Start(14));
        var expired = await CreateBookingAsync(customer, serviceId, 3, Start(15));
        await _factory.WithDbAsync(async db =>
        {
            var b = await db.Bookings.SingleAsync(x => x.Id == expired);
            b.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        });

        var ids = await BoardIdsAsync(worker);
        Assert.Contains(a, ids);
        Assert.Contains(c, ids);
        Assert.Contains(e, ids);
        Assert.DoesNotContain(otherArea, ids);
        Assert.DoesNotContain(expired, ids);
        Assert.True(Array.IndexOf(ids, a) < Array.IndexOf(ids, e), "Giờ hẹn sớm hơn phải đứng trước");

        // Khong lo dia chi / ten / SDT truoc khi nhan (D14)
        var item = (await (await _client.SendAsync(HttpMethod.Get, $"{JobsUrl}?pageSize=50", worker)).ReadJsonAsync())
            .GetProperty("items").EnumerateArray().Single(i => i.GetProperty("id").GetInt32() == a);
        Assert.False(item.TryGetProperty("addressDetail", out _));
        Assert.False(item.TryGetProperty("contactPhone", out _));
        Assert.False(item.TryGetProperty("contactName", out _));
        Assert.Equal("Gọi trước khi đến", item.GetProperty("note").GetString());
        Assert.Equal(200_000m, item.GetProperty("totalPrice").GetDecimal());

        // Loc theo khu vuc
        var only9 = await BoardIdsAsync(worker, "&districtId=9");
        Assert.Contains(e, only9);
        Assert.DoesNotContain(a, only9);

        // Nhan A -> A bien mat, C (trung lich voi A) cung bien mat, E van con
        Assert.Equal(HttpStatusCode.OK, (await AcceptAsync(worker, a)).StatusCode);
        ids = await BoardIdsAsync(worker);
        Assert.DoesNotContain(a, ids);
        Assert.DoesNotContain(c, ids);
        Assert.Contains(e, ids);
    }

    // ---------- WK-3: hai nguoi cung nhan ----------

    [Fact]
    public async Task WK3_TwoWorkersAcceptSameJob_ExactlyOneWins()
    {
        var (customer, serviceId) = await CustomerAndServiceAsync();
        var (w1, id1) = await ApprovedWorkerAsync(5);
        var (w2, id2) = await ApprovedWorkerAsync(5);
        var jobId = await CreateBookingAsync(customer, serviceId, 5, Start(9));

        var results = await Task.WhenAll(AcceptAsync(w1, jobId), AcceptAsync(w2, jobId));

        Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
        var loser = Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal("BOOKING_ALREADY_TAKEN", await loser.ReadCodeAsync());

        var winnerId = results[0].StatusCode == HttpStatusCode.OK ? id1 : id2;
        var saved = await _factory.WithDbAsync(db => db.Bookings.AsNoTracking().SingleAsync(b => b.Id == jobId));
        Assert.Equal(winnerId, saved.WorkerId);
        Assert.Equal(BookingStatus.Confirmed, saved.Status);
        var confirmRows = await _factory.WithDbAsync(db => db.BookingStatusHistories
            .CountAsync(h => h.BookingId == jobId && h.OldStatus == BookingStatus.Pending && h.NewStatus == BookingStatus.Confirmed));
        Assert.Equal(1, confirmRows);
    }

    [Fact]
    public async Task WK3_RowVersion_RejectsSecondWriterOfSameBooking()
    {
        // Kiem tra co che chong ghi de: hai ngu canh cung doc don, nguoi luu sau bi tu choi
        var (customer, serviceId) = await CustomerAndServiceAsync();
        var jobId = await CreateBookingAsync(customer, serviceId, 5, Start(13));
        var (_, w1) = await ApprovedWorkerAsync(5);
        var (_, w2) = await ApprovedWorkerAsync(5);

        using var scope1 = _factory.Services.CreateScope();
        using var scope2 = _factory.Services.CreateScope();
        var db1 = scope1.ServiceProvider.GetRequiredService<AppDbContext>();
        var db2 = scope2.ServiceProvider.GetRequiredService<AppDbContext>();
        var b1 = await db1.Bookings.SingleAsync(b => b.Id == jobId);
        var b2 = await db2.Bookings.SingleAsync(b => b.Id == jobId);

        b1.WorkerId = w1; b1.Status = BookingStatus.Confirmed;
        await db1.SaveChangesAsync();
        b2.WorkerId = w2; b2.Status = BookingStatus.Confirmed;
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db2.SaveChangesAsync());
    }

    // ---------- WK-4: nhan sai ----------

    [Fact]
    public async Task WK4_AcceptOutsideArea_OrMissing_Is404()
    {
        var (customer, serviceId) = await CustomerAndServiceAsync();
        var (worker, _) = await ApprovedWorkerAsync(7);
        var other = await CreateBookingAsync(customer, serviceId, 8, Start(9));

        Assert.Equal(HttpStatusCode.NotFound, (await AcceptAsync(worker, other)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AcceptAsync(worker, 999999)).StatusCode);
        var status = await _factory.WithDbAsync(db => db.Bookings.Where(b => b.Id == other).Select(b => b.Status).SingleAsync());
        Assert.Equal(BookingStatus.Pending, status);
    }

    [Fact]
    public async Task WK4_AcceptOverlappingJob_IsSlotConflict()
    {
        var (customer, serviceId) = await CustomerAndServiceAsync();
        var (worker, _) = await ApprovedWorkerAsync(7);
        var first = await CreateBookingAsync(customer, serviceId, 7, Start(9, daysAhead: 4));   // 09:00-11:00
        var second = await CreateBookingAsync(customer, serviceId, 7, Start(11, daysAhead: 4, minute: 0)); // can dem 30'
        var third = await CreateBookingAsync(customer, serviceId, 7, Start(11, daysAhead: 4, minute: 30)); // du dem

        Assert.Equal(HttpStatusCode.OK, (await AcceptAsync(worker, first)).StatusCode);
        var res = await AcceptAsync(worker, second);
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("BOOKING_SLOT_CONFLICT", await res.ReadCodeAsync());
        Assert.Equal(HttpStatusCode.OK, (await AcceptAsync(worker, third)).StatusCode);
    }

    [Fact]
    public async Task WK4_AcceptTakenCancelledOrExpired_IsConflict()
    {
        var (customer, serviceId) = await CustomerAndServiceAsync();
        var (worker, _) = await ApprovedWorkerAsync(10);
        var taken = await CreateBookingAsync(customer, serviceId, 10, Start(8, daysAhead: 5));
        var cancelled = await CreateBookingAsync(customer, serviceId, 10, Start(12, daysAhead: 5));
        var expired = await CreateBookingAsync(customer, serviceId, 10, Start(16, daysAhead: 5));
        await _client.SendAsync(HttpMethod.Patch, $"/api/v1/bookings/{cancelled}/cancel", customer, new { });
        await _factory.WithDbAsync(async db =>
        {
            var b = await db.Bookings.SingleAsync(x => x.Id == expired);
            b.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        });

        Assert.Equal(HttpStatusCode.OK, (await AcceptAsync(worker, taken)).StatusCode);
        var again = await AcceptAsync(worker, taken);
        Assert.Equal("BOOKING_ALREADY_TAKEN", await again.ReadCodeAsync());

        var c = await AcceptAsync(worker, cancelled);
        Assert.Equal(HttpStatusCode.Conflict, c.StatusCode);
        Assert.Equal("BOOKING_INVALID_TRANSITION", await c.ReadCodeAsync());

        var e = await AcceptAsync(worker, expired);
        Assert.Equal("BOOKING_INVALID_TRANSITION", await e.ReadCodeAsync());
    }

    // ---------- WK-5: sau khi nhan ----------

    [Fact]
    public async Task WK5_AfterAccept_WorkerSeesContact_CustomerSeesWorker()
    {
        var (customer, serviceId) = await CustomerAndServiceAsync();
        var (worker, workerId) = await ApprovedWorkerAsync(11);
        var id = await CreateBookingAsync(customer, serviceId, 11, Start(9));

        var res = await AcceptAsync(worker, id);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var job = await res.ReadJsonAsync();
        Assert.Equal("Confirmed", job.GetProperty("status").GetString());
        Assert.Equal("Số 7 ngõ Bí Mật", job.GetProperty("addressDetail").GetString());
        Assert.Equal("0988777666", job.GetProperty("contactPhone").GetString());
        Assert.Equal("Khách Hàng Test", job.GetProperty("contactName").GetString());
        Assert.False(job.GetProperty("canStart").GetBoolean()); // con 2 ngay
        Assert.Equal("Worker", job.GetProperty("history")[1].GetProperty("changedByRole").GetString());

        var saved = await _factory.WithDbAsync(db => db.Bookings.AsNoTracking().SingleAsync(b => b.Id == id));
        Assert.Equal(workerId, saved.WorkerId);
        Assert.NotNull(saved.AcceptedAt);

        var forCustomer = await (await _client.SendAsync(HttpMethod.Get, $"/api/v1/bookings/{id}", customer)).ReadJsonAsync();
        Assert.Equal("Confirmed", forCustomer.GetProperty("status").GetString());
        Assert.Equal("Nguyễn Văn Test", forCustomer.GetProperty("worker").GetProperty("fullName").GetString());

        var mine = await (await _client.SendAsync(HttpMethod.Get, $"{MyUrl}?status=Confirmed", worker)).ReadJsonAsync();
        var row = mine.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("id").GetInt32() == id);
        Assert.Equal("Khách Hàng Test", row.GetProperty("contactName").GetString());
    }

    [Fact]
    public async Task CustomerCancelsAfterAccept_WorkerSeesCancelled_ContactHidden()
    {
        var (customer, serviceId) = await CustomerAndServiceAsync();
        var (worker, _) = await ApprovedWorkerAsync(12);
        var id = await CreateBookingAsync(customer, serviceId, 12, Start(9));
        await AcceptAsync(worker, id);

        Assert.Equal(HttpStatusCode.OK,
            (await _client.SendAsync(HttpMethod.Patch, $"/api/v1/bookings/{id}/cancel", customer, new { reason = "Bận" })).StatusCode);

        var job = await (await _client.SendAsync(HttpMethod.Get, $"{MyUrl}/{id}", worker)).ReadJsonAsync();
        Assert.Equal("Cancelled", job.GetProperty("status").GetString());
        Assert.Equal("Customer", job.GetProperty("cancelledBy").GetString());
        Assert.Equal(JsonValueKind.Null, job.GetProperty("addressDetail").ValueKind);
        Assert.Equal(JsonValueKind.Null, job.GetProperty("contactPhone").ValueKind);
        Assert.Equal("BOOKING_INVALID_TRANSITION", await (await ActAsync(worker, id, "start")).ReadCodeAsync());
    }

    // ---------- WK-7: viec cua nguoi khac ----------

    [Fact]
    public async Task WK7_OtherWorkersJob_Is404()
    {
        var (customer, serviceId) = await CustomerAndServiceAsync();
        var (owner, _) = await ApprovedWorkerAsync(2);
        var (stranger, _) = await ApprovedWorkerAsync(2);
        var id = await CreateBookingAsync(customer, serviceId, 2, Start(9, daysAhead: 6));
        await AcceptAsync(owner, id);
        await MoveStartAsync(id, DateTime.UtcNow.AddMinutes(10));

        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(HttpMethod.Get, $"{MyUrl}/{id}", stranger)).StatusCode);
        foreach (var action in new[] { "start", "complete", "paid" })
            Assert.Equal(HttpStatusCode.NotFound, (await ActAsync(stranger, id, action)).StatusCode);

        var status = await _factory.WithDbAsync(db => db.Bookings.Where(b => b.Id == id).Select(b => b.Status).SingleAsync());
        Assert.Equal(BookingStatus.Confirmed, status);
    }

    // ---------- WK-8, WK-9: bat dau / hoan thanh / da thu tien ----------

    [Fact]
    public async Task WK8_WK9_StartTooEarly_ThenFullFlow()
    {
        var (customer, serviceId) = await CustomerAndServiceAsync();
        var (worker, workerId) = await ApprovedWorkerAsync(1);
        var id = await CreateBookingAsync(customer, serviceId, 1, Start(9, daysAhead: 7));
        await AcceptAsync(worker, id);

        // Con 7 ngay -> chua duoc bat dau; chua bat dau thi chua hoan thanh / thu tien
        var early = await ActAsync(worker, id, "start");
        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
        Assert.Equal("BOOKING_INVALID_TRANSITION", await early.ReadCodeAsync());
        Assert.Contains("Chưa tới giờ", (await early.ReadJsonAsync()).GetProperty("title").GetString());
        Assert.Equal("BOOKING_INVALID_TRANSITION", await (await ActAsync(worker, id, "complete")).ReadCodeAsync());
        Assert.Equal("BOOKING_INVALID_TRANSITION", await (await ActAsync(worker, id, "paid")).ReadCodeAsync());

        // Con 20 phut toi gio hen -> duoc bat dau
        await MoveStartAsync(id, DateTime.UtcNow.AddMinutes(20));
        var detail = await (await _client.SendAsync(HttpMethod.Get, $"{MyUrl}/{id}", worker)).ReadJsonAsync();
        Assert.True(detail.GetProperty("canStart").GetBoolean());

        var started = await ActAsync(worker, id, "start");
        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
        var s = await started.ReadJsonAsync();
        Assert.Equal("InProgress", s.GetProperty("status").GetString());
        Assert.True(s.GetProperty("canComplete").GetBoolean());

        // Khach khong huy duoc viec dang lam
        Assert.Equal("BOOKING_INVALID_TRANSITION",
            await (await _client.SendAsync(HttpMethod.Patch, $"/api/v1/bookings/{id}/cancel", customer, new { })).ReadCodeAsync());

        var before = await _factory.WithDbAsync(db => db.WorkerProfiles.Where(w => w.UserId == workerId).Select(w => w.CompletedCount).SingleAsync());
        var completed = await ActAsync(worker, id, "complete");
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
        var c = await completed.ReadJsonAsync();
        Assert.Equal("Completed", c.GetProperty("status").GetString());
        Assert.True(c.GetProperty("canMarkPaid").GetBoolean());
        Assert.NotEqual(JsonValueKind.Null, c.GetProperty("completedAt").ValueKind);
        var after = await _factory.WithDbAsync(db => db.WorkerProfiles.Where(w => w.UserId == workerId).Select(w => w.CompletedCount).SingleAsync());
        Assert.Equal(before + 1, after);

        var history = c.GetProperty("history").EnumerateArray().Select(h => h.GetProperty("newStatus").GetString()).ToArray();
        Assert.Equal(new[] { "Pending", "Confirmed", "InProgress", "Completed" }, history);

        // WK-9: da thu tien, lan 2 bi tu choi
        var paid = await ActAsync(worker, id, "paid");
        Assert.Equal(HttpStatusCode.OK, paid.StatusCode);
        var p = await paid.ReadJsonAsync();
        Assert.Equal("Paid", p.GetProperty("paymentStatus").GetString());
        Assert.NotEqual(JsonValueKind.Null, p.GetProperty("paidAt").ValueKind);
        Assert.False(p.GetProperty("canMarkPaid").GetBoolean());
        Assert.Equal("BOOKING_INVALID_TRANSITION", await (await ActAsync(worker, id, "paid")).ReadCodeAsync());

        var forCustomer = await (await _client.SendAsync(HttpMethod.Get, $"/api/v1/bookings/{id}", customer)).ReadJsonAsync();
        Assert.Equal("Completed", forCustomer.GetProperty("status").GetString());
        Assert.Equal("Paid", forCustomer.GetProperty("paymentStatus").GetString());
    }

    // ---------- WK-10: bi tam ngung van lam not viec da nhan ----------

    [Fact]
    public async Task WK10_SuspendedWorker_FinishesAcceptedJob_ButNoNewJobs()
    {
        var (customer, serviceId) = await CustomerAndServiceAsync();
        var (worker, workerId) = await ApprovedWorkerAsync(4);
        var id = await CreateBookingAsync(customer, serviceId, 4, Start(9, daysAhead: 8));
        await AcceptAsync(worker, id);
        await MoveStartAsync(id, DateTime.UtcNow.AddMinutes(5));
        await _factory.WithDbAsync(async db =>
        {
            var p = await db.WorkerProfiles.SingleAsync(w => w.UserId == workerId);
            p.ApprovalStatus = WorkerApprovalStatus.Suspended;
            await db.SaveChangesAsync();
        });

        Assert.Equal("WORKER_NOT_APPROVED", await (await _client.SendAsync(HttpMethod.Get, JobsUrl, worker)).ReadCodeAsync());
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(HttpMethod.Get, $"{MyUrl}/{id}", worker)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ActAsync(worker, id, "start")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ActAsync(worker, id, "complete")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ActAsync(worker, id, "paid")).StatusCode);
    }

    // ---------- Danh sach viec cua toi ----------

    [Fact]
    public async Task MyBookings_OnlyMine_UpcomingSortedAscending()
    {
        var (customer, serviceId) = await CustomerAndServiceAsync();
        var (worker, _) = await ApprovedWorkerAsync(6);
        var (other, _) = await ApprovedWorkerAsync(6);
        var later = await CreateBookingAsync(customer, serviceId, 6, Start(9, daysAhead: 9));
        var sooner = await CreateBookingAsync(customer, serviceId, 6, Start(9, daysAhead: 8));
        var notMine = await CreateBookingAsync(customer, serviceId, 6, Start(15, daysAhead: 8));
        await AcceptAsync(worker, later);
        await AcceptAsync(worker, sooner);
        await AcceptAsync(other, notMine);

        var res = await (await _client.SendAsync(HttpMethod.Get, $"{MyUrl}?status=Confirmed", worker)).ReadJsonAsync();
        var ids = res.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt32()).ToArray();
        Assert.Equal(new[] { sooner, later }, ids);
        Assert.Equal(2, res.GetProperty("total").GetInt32());

        var all = await (await _client.SendAsync(HttpMethod.Get, MyUrl, worker)).ReadJsonAsync();
        Assert.Equal(2, all.GetProperty("total").GetInt32());
    }
}
