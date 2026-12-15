using System.Net;
using System.Text.Json;
using HomeCleaning.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static HomeCleaning.Tests.Infrastructure.BookingFlow;
using static HomeCleaning.Tests.Infrastructure.TestHelpers;

namespace HomeCleaning.Tests.Bookings;

/// <summary>AC RV-1 ... RV-7 (S6, D48, D49): khach danh gia nhan vien, diem trung binh, Admin an/hien.</summary>
[Collection("api")]
public class ReviewTests
{
    private const string AdminUrl = "/api/v1/admin/reviews";

    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;
    private readonly BookingFlow _flow;

    public ReviewTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _flow = new BookingFlow(factory, _client);
    }

    private Task<HttpResponseMessage> ReviewAsync(string customer, int bookingId, object body) =>
        _client.SendAsync(HttpMethod.Post, $"/api/v1/bookings/{bookingId}/review", customer, body);

    private Task<(decimal Avg, int Count)> WorkerRatingAsync(int workerId) => _factory.WithDbAsync(db =>
        db.WorkerProfiles.AsNoTracking().Where(w => w.UserId == workerId)
            .Select(w => ValueTuple.Create(w.AvgRating, w.ReviewCount)).SingleAsync());

    /// <summary>Khach + nhan vien (khu vuc rieng) + dich vu.</summary>
    private async Task<(string Customer, string Worker, int WorkerId, int ServiceId, int District)> SetupAsync(int district)
    {
        var (customer, _) = await _flow.UserAsync("Customer");
        var (worker, workerId) = await _flow.ApprovedWorkerAsync(district);
        return (customer, worker, workerId, await _flow.ServiceAsync(), district);
    }

    // ---------- RV-1: danh gia hop le ----------

    [Fact]
    public async Task RV1_ReviewCompletedBooking_UpdatesWorkerRating()
    {
        var s = await SetupAsync(1);
        var first = await _flow.CompletedBookingAsync(s.Customer, s.Worker, s.ServiceId, s.District, daysAhead: 10);
        var second = await _flow.CompletedBookingAsync(s.Customer, s.Worker, s.ServiceId, s.District, daysAhead: 11);

        var detail = await (await _client.SendAsync(HttpMethod.Get, $"/api/v1/bookings/{first}", s.Customer)).ReadJsonAsync();
        Assert.True(detail.GetProperty("canReview").GetBoolean());
        Assert.NotEqual(JsonValueKind.Null, detail.GetProperty("reviewDeadline").ValueKind);

        var res = await ReviewAsync(s.Customer, first, new { rating = 5, comment = "  Làm rất sạch  " });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var created = await res.ReadJsonAsync();
        Assert.Equal(5, created.GetProperty("rating").GetInt32());
        Assert.Equal("Làm rất sạch", created.GetProperty("comment").GetString());
        Assert.Equal((5.00m, 1), await WorkerRatingAsync(s.WorkerId));

        Assert.Equal(HttpStatusCode.Created, (await ReviewAsync(s.Customer, second, new { rating = 4 })).StatusCode);
        Assert.Equal((4.50m, 2), await WorkerRatingAsync(s.WorkerId));

        // Khach thay danh gia cua minh, het nut danh gia; diem nhan vien hien tren don
        detail = await (await _client.SendAsync(HttpMethod.Get, $"/api/v1/bookings/{first}", s.Customer)).ReadJsonAsync();
        Assert.False(detail.GetProperty("canReview").GetBoolean());
        Assert.Equal(5, detail.GetProperty("review").GetProperty("rating").GetInt32());
        Assert.Equal(4.5m, detail.GetProperty("worker").GetProperty("avgRating").GetDecimal());
        Assert.Equal(2, detail.GetProperty("worker").GetProperty("reviewCount").GetInt32());

        // Nhan vien thay danh gia tren viec + trong danh sach (khong co ten khach)
        var job = await (await _client.SendAsync(HttpMethod.Get, $"{MyJobsUrl}/{first}", s.Worker)).ReadJsonAsync();
        Assert.Equal(5, job.GetProperty("review").GetProperty("rating").GetInt32());
        var mine = await (await _client.SendAsync(HttpMethod.Get, "/api/v1/workers/me/reviews", s.Worker)).ReadJsonAsync();
        Assert.Equal(2, mine.GetProperty("total").GetInt32());
        var top = mine.GetProperty("items")[0];
        Assert.Equal(second, top.GetProperty("bookingId").GetInt32()); // moi nhat truoc
        Assert.False(top.TryGetProperty("customerName", out _));
    }

    // ---------- RV-2: don chua hoan thanh ----------

    [Fact]
    public async Task RV2_ReviewNotCompletedBooking_IsNotAllowed()
    {
        var s = await SetupAsync(2);
        var pending = await _flow.BookingAsync(s.Customer, s.ServiceId, s.District, Start(9, daysAhead: 3));
        var confirmed = await _flow.BookingAsync(s.Customer, s.ServiceId, s.District, Start(14, daysAhead: 3));
        await _flow.AcceptAsync(s.Worker, confirmed);

        foreach (var id in new[] { pending, confirmed })
        {
            var res = await ReviewAsync(s.Customer, id, new { rating = 5 });
            Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
            Assert.Equal("REVIEW_NOT_ALLOWED", await res.ReadCodeAsync());
        }
        Assert.Equal(0, await _factory.WithDbAsync(db => db.Reviews.CountAsync(r => r.BookingId == pending || r.BookingId == confirmed)));
    }

    // ---------- RV-3: danh gia lan 2 ----------

    [Fact]
    public async Task RV3_SecondReview_IsDuplicate_EvenWhenSentTogether()
    {
        var s = await SetupAsync(4);
        var id = await _flow.CompletedBookingAsync(s.Customer, s.Worker, s.ServiceId, s.District, daysAhead: 10);

        var results = await Task.WhenAll(ReviewAsync(s.Customer, id, new { rating = 5 }), ReviewAsync(s.Customer, id, new { rating = 1 }));
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.Created);
        var loser = Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal("REVIEW_DUPLICATE", await loser.ReadCodeAsync());

        var again = await ReviewAsync(s.Customer, id, new { rating = 3 });
        Assert.Equal("REVIEW_DUPLICATE", await again.ReadCodeAsync());
        Assert.Equal(1, await _factory.WithDbAsync(db => db.Reviews.CountAsync(r => r.BookingId == id)));
        Assert.Equal(1, (await WorkerRatingAsync(s.WorkerId)).Count);
    }

    [Fact]
    public async Task Rating_TwoReviewsOfSameWorkerAtOnce_BothCounted()
    {
        var s = await SetupAsync(5);
        var a = await _flow.CompletedBookingAsync(s.Customer, s.Worker, s.ServiceId, s.District, daysAhead: 10);
        var b = await _flow.CompletedBookingAsync(s.Customer, s.Worker, s.ServiceId, s.District, daysAhead: 11);

        var results = await Task.WhenAll(ReviewAsync(s.Customer, a, new { rating = 5 }), ReviewAsync(s.Customer, b, new { rating = 2 }));
        Assert.All(results, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        Assert.Equal((3.50m, 2), await WorkerRatingAsync(s.WorkerId));
    }

    // ---------- RV-4: don cua nguoi khac ----------

    [Fact]
    public async Task RV4_ReviewOtherCustomersBooking_Is404()
    {
        var s = await SetupAsync(6);
        var (stranger, _) = await _flow.UserAsync("Customer");
        var id = await _flow.CompletedBookingAsync(s.Customer, s.Worker, s.ServiceId, s.District, daysAhead: 10);

        Assert.Equal(HttpStatusCode.NotFound, (await ReviewAsync(stranger, id, new { rating = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ReviewAsync(s.Customer, 999999, new { rating = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ReviewAsync(s.Worker, id, new { rating = 5 })).StatusCode);
        Assert.Equal(0, await _factory.WithDbAsync(db => db.Reviews.CountAsync(r => r.BookingId == id)));
    }

    // ---------- RV-5: du lieu sai ----------

    [Fact]
    public async Task RV5_InvalidRatingOrComment_Is400()
    {
        var s = await SetupAsync(7);
        var id = await _flow.CompletedBookingAsync(s.Customer, s.Worker, s.ServiceId, s.District, daysAhead: 10);

        foreach (var body in new object[] { new { rating = 0 }, new { rating = 6 }, new { comment = "Thiếu sao" },
                     new { rating = 5, comment = new string('a', 1001) } })
        {
            var res = await ReviewAsync(s.Customer, id, body);
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
            Assert.Equal("VALIDATION_FAILED", await res.ReadCodeAsync());
        }
        Assert.Equal(0, await _factory.WithDbAsync(db => db.Reviews.CountAsync(r => r.BookingId == id)));
    }

    // ---------- RV-6: qua 14 ngay ----------

    [Fact]
    public async Task RV6_ReviewAfter14Days_IsNotAllowed()
    {
        var s = await SetupAsync(8);
        var old = await _flow.CompletedBookingAsync(s.Customer, s.Worker, s.ServiceId, s.District, daysAhead: 10);
        var recent = await _flow.CompletedBookingAsync(s.Customer, s.Worker, s.ServiceId, s.District, daysAhead: 11);
        await _factory.WithDbAsync(async db =>
        {
            (await db.Bookings.SingleAsync(b => b.Id == old)).CompletedAt = DateTime.UtcNow.AddDays(-14).AddMinutes(-1);
            (await db.Bookings.SingleAsync(b => b.Id == recent)).CompletedAt = DateTime.UtcNow.AddDays(-13);
            await db.SaveChangesAsync();
        });

        var detail = await (await _client.SendAsync(HttpMethod.Get, $"/api/v1/bookings/{old}", s.Customer)).ReadJsonAsync();
        Assert.False(detail.GetProperty("canReview").GetBoolean());
        var res = await ReviewAsync(s.Customer, old, new { rating = 4 });
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("REVIEW_NOT_ALLOWED", await res.ReadCodeAsync());

        Assert.Equal(HttpStatusCode.Created, (await ReviewAsync(s.Customer, recent, new { rating = 4 })).StatusCode);
    }

    // ---------- RV-7: Admin an / hien ----------

    [Fact]
    public async Task RV7_AdminHidesReview_RatingRecalculated()
    {
        var s = await SetupAsync(10);
        var good = await _flow.CompletedBookingAsync(s.Customer, s.Worker, s.ServiceId, s.District, daysAhead: 10);
        var bad = await _flow.CompletedBookingAsync(s.Customer, s.Worker, s.ServiceId, s.District, daysAhead: 11);
        await ReviewAsync(s.Customer, good, new { rating = 5 });
        var badReviewId = (await (await ReviewAsync(s.Customer, bad, new { rating = 1, comment = "Lời lẽ xấu" })).ReadJsonAsync())
            .GetProperty("id").GetInt32();
        Assert.Equal((3.00m, 2), await WorkerRatingAsync(s.WorkerId));

        var admin = await AdminTokenAsync(_factory, _client);
        var hide = await _client.SendAsync(HttpMethod.Patch, $"{AdminUrl}/{badReviewId}/visibility", admin, new { isVisible = false });
        Assert.Equal(HttpStatusCode.OK, hide.StatusCode);
        var hidden = await hide.ReadJsonAsync();
        Assert.False(hidden.GetProperty("isVisible").GetBoolean());
        Assert.Equal("Nguyễn Văn Test", hidden.GetProperty("workerName").GetString());
        Assert.Equal((5.00m, 1), await WorkerRatingAsync(s.WorkerId));

        // Nhan vien khong thay danh gia da an; khach van thay cua minh (kem isVisible = false)
        var mine = await (await _client.SendAsync(HttpMethod.Get, "/api/v1/workers/me/reviews", s.Worker)).ReadJsonAsync();
        Assert.Equal(1, mine.GetProperty("total").GetInt32());
        var job = await (await _client.SendAsync(HttpMethod.Get, $"{MyJobsUrl}/{bad}", s.Worker)).ReadJsonAsync();
        Assert.Equal(JsonValueKind.Null, job.GetProperty("review").ValueKind);
        var forCustomer = await (await _client.SendAsync(HttpMethod.Get, $"/api/v1/bookings/{bad}", s.Customer)).ReadJsonAsync();
        Assert.False(forCustomer.GetProperty("review").GetProperty("isVisible").GetBoolean());

        // Loc danh sach Admin
        var list = await (await _client.SendAsync(HttpMethod.Get, $"{AdminUrl}?isVisible=false&pageSize=50", admin)).ReadJsonAsync();
        Assert.Contains(list.GetProperty("items").EnumerateArray(), i => i.GetProperty("id").GetInt32() == badReviewId);
        Assert.All(list.GetProperty("items").EnumerateArray(), i => Assert.False(i.GetProperty("isVisible").GetBoolean()));

        // Gui lai cung gia tri: khong doi gi; hien lai -> diem quay ve
        Assert.Equal(HttpStatusCode.OK,
            (await _client.SendAsync(HttpMethod.Patch, $"{AdminUrl}/{badReviewId}/visibility", admin, new { isVisible = false })).StatusCode);
        Assert.Equal((5.00m, 1), await WorkerRatingAsync(s.WorkerId));
        await _client.SendAsync(HttpMethod.Patch, $"{AdminUrl}/{badReviewId}/visibility", admin, new { isVisible = true });
        Assert.Equal((3.00m, 2), await WorkerRatingAsync(s.WorkerId));
    }

    [Fact]
    public async Task AdminReviews_RequireAdmin_AndValidate()
    {
        var (customer, _) = await _flow.UserAsync("Customer");
        var admin = await AdminTokenAsync(_factory, _client);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(HttpMethod.Get, AdminUrl, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(HttpMethod.Get, AdminUrl, customer)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await _client.SendAsync(HttpMethod.Patch, $"{AdminUrl}/1/visibility", customer, new { isVisible = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.SendAsync(HttpMethod.Patch, $"{AdminUrl}/999999/visibility", admin, new { isVisible = false })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.SendAsync(HttpMethod.Patch, $"{AdminUrl}/1/visibility", admin, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.SendAsync(HttpMethod.Get, $"{AdminUrl}?rating=9", admin)).StatusCode);
    }
}
