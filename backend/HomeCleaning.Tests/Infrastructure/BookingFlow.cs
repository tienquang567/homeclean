using System.Net;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;
using static HomeCleaning.Tests.Infrastructure.TestHelpers;

namespace HomeCleaning.Tests.Infrastructure;

/// <summary>
/// Dung nhanh du lieu cho test luong don (S6): khach, nhan vien da duyet, dich vu, don, nhan / bat dau / hoan thanh.
/// Moi thao tac nghiep vu di qua API that; chi "thoi gian troi qua" va trang thai duyet la sua thang DB.
/// </summary>
public class BookingFlow
{
    public const string MyJobsUrl = "/api/v1/workers/me/bookings";
    private static readonly TimeSpan Vn = TimeSpan.FromHours(7);

    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;

    public BookingFlow(TestApiFactory factory, HttpClient client)
    {
        _factory = factory;
        _client = client;
    }

    /// <summary>Gio hen theo gio VN, "daysAhead" ngay nua, dang chuoi co +07:00.</summary>
    public static string Start(int hour, int daysAhead = 2, int minute = 0)
    {
        var vnToday = DateTime.SpecifyKind(DateTime.UtcNow.Add(Vn).Date, DateTimeKind.Unspecified);
        return new DateTimeOffset(vnToday.AddDays(daysAhead).AddHours(hour).AddMinutes(minute), Vn).ToString("yyyy-MM-ddTHH:mm:sszzz");
    }

    public async Task<(string Token, int Id)> UserAsync(string accountType)
    {
        var email = NewEmail();
        var token = await _client.RegisterAndLoginAsync(accountType, email);
        var id = await _factory.WithDbAsync(db => db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync());
        return (token, id);
    }

    public async Task<(string Token, int Id)> ApprovedWorkerAsync(params int[] districtIds)
    {
        var (token, id) = await UserAsync("Worker");
        await _factory.WithDbAsync(async db =>
        {
            var p = await db.WorkerProfiles.SingleAsync(w => w.UserId == id);
            p.Introduction = "Nhân viên test, cẩn thận và đúng giờ.";
            p.ApprovalStatus = WorkerApprovalStatus.Approved;
            foreach (var d in districtIds) db.WorkerAreas.Add(new WorkerArea { WorkerId = id, DistrictId = d });
            await db.SaveChangesAsync();
        });
        return (token, id);
    }

    public Task<int> ServiceAsync() => _factory.WithDbAsync(async db =>
    {
        var s = new Service
        {
            CategoryId = 1, Name = "Dịch vụ S6 " + Guid.NewGuid().ToString("N")[..6], Description = "Mô tả",
            PricingType = PricingType.PerHour, Price = 100_000, DurationMinutes = 60, MinQuantity = 2, MaxQuantity = 8,
            IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        db.Services.Add(s);
        await db.SaveChangesAsync();
        return s.Id;
    });

    /// <summary>Khach tao don 2 gio qua API.</summary>
    public async Task<int> BookingAsync(string customerToken, int serviceId, int districtId, string start, string paymentMethod = "Cash")
    {
        var res = await _client.SendAsync(HttpMethod.Post, "/api/v1/bookings", customerToken, new
        {
            serviceId, districtId, scheduledStart = start, quantity = 2,
            addressDetail = "Số 9 phố Thử", contactName = "Khách S6", contactPhone = "0988111222",
            paymentMethod
        });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.ReadJsonAsync()).GetProperty("id").GetInt32();
    }

    public async Task AcceptAsync(string workerToken, int bookingId) =>
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(HttpMethod.Post, $"/api/v1/jobs/{bookingId}/accept", workerToken)).StatusCode);

    public Task<HttpResponseMessage> ActAsync(string workerToken, int bookingId, string action, object? body = null) =>
        _client.SendAsync(HttpMethod.Patch, $"{MyJobsUrl}/{bookingId}/{action}", workerToken, body);

    /// <summary>Doi gio hen (gia lap thoi gian troi qua), giu nguyen thoi luong.</summary>
    public Task MoveStartAsync(int bookingId, DateTime startUtc) => _factory.WithDbAsync(async db =>
    {
        var b = await db.Bookings.SingleAsync(x => x.Id == bookingId);
        var length = b.ScheduledEnd - b.ScheduledStart;
        b.ScheduledStart = startUtc;
        b.ScheduledEnd = startUtc + length;
        await db.SaveChangesAsync();
    });

    /// <summary>Don da hoan thanh: khach dat -> nhan vien nhan -> (toi gio) bat dau -> hoan thanh.</summary>
    public async Task<int> CompletedBookingAsync(string customerToken, string workerToken, int serviceId, int districtId, int daysAhead,
        string paymentMethod = "Cash")
    {
        var id = await BookingAsync(customerToken, serviceId, districtId, Start(9, daysAhead), paymentMethod);
        await AcceptAsync(workerToken, id);
        await MoveStartAsync(id, DateTime.UtcNow.AddMinutes(10));
        Assert.Equal(HttpStatusCode.OK, (await ActAsync(workerToken, id, "start")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ActAsync(workerToken, id, "complete")).StatusCode);
        return id;
    }
}
