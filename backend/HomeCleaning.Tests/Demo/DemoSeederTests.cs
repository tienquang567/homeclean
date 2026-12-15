using System.Net;
using HomeCleaning.Application.Bookings;
using HomeCleaning.Application.Wallet;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using HomeCleaning.Infrastructure.Data;
using HomeCleaning.Infrastructure.Security;
using HomeCleaning.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Tests.Demo;

/// <summary>Du lieu demo (D53). Dung database rieng, khong chung voi collection "api", vi lenh nay ghi vao ca he thong.</summary>
public class DemoSeederTests : IClassFixture<TestApiFactory>
{
    private const string Password = "DemoTest123";
    private static readonly BookingOptions Options = new();

    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;

    public DemoSeederTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private Task<DemoSeedResult> SeedAsync(DateTime nowUtc, bool reset = true) => _factory.WithDbAsync(async db =>
    {
        if (!await db.Users.AnyAsync(u => u.Role == UserRole.Admin)) await TestHelpers.CreateAdminAsync(_factory);
        return await new DemoSeeder(db, new PasswordService(), Options, new WalletOptions(), nowUtc).SeedAsync(Password, reset);
    });

    /// <summary>Hom nay theo gio VN, vao gio:phut cho truoc, doi sang UTC.</summary>
    private static DateTime VnTime(int hour, int minute) =>
        DateTime.SpecifyKind((DateTime.UtcNow + Options.Offset).Date.AddHours(hour).AddMinutes(minute) - Options.Offset, DateTimeKind.Utc);

    [Theory]
    [InlineData(0, 5)]
    [InlineData(2, 0)]
    [InlineData(5, 45)]
    [InlineData(6, 10)]
    [InlineData(12, 0)]
    [InlineData(19, 40)]
    [InlineData(23, 55)]
    public async Task Seed_AtAnyHour_GivesConsistentData(int hour, int minute)
    {
        var now = VnTime(hour, minute);
        Assert.True((await SeedAsync(now)).Created);

        await _factory.WithDbAsync(async db =>
        {
            var bookings = await DemoBookings(db).Include(b => b.StatusHistories).Include(b => b.Review).ToListAsync();
            var workers = await db.WorkerProfiles.Include(w => w.Areas).Where(w => w.User.Email.EndsWith(DemoSeeder.EmailDomain)).ToListAsync();

            // Vi (D56): moi don da quyet toan dung mot lan; nhan vien demo du tien cho yeu cau rut dang cho
            var wallet = await db.WalletTransactions.Where(t => t.Worker.User.Email.EndsWith(DemoSeeder.EmailDomain)).ToListAsync();
            Assert.Equal(bookings.Count(b => b.Status == BookingStatus.Completed) - 1, wallet.Count(t => t.BookingId != null)); // tru don cho xac nhan chuyen khoan
            var requests = await db.WalletRequests.Where(r => r.Worker.User.Email.EndsWith(DemoSeeder.EmailDomain)).ToListAsync();
            Assert.Equal(3, requests.Count);
            foreach (var r in requests.Where(r => r is { Type: WalletRequestType.Withdrawal, Status: WalletRequestStatus.Pending }))
                Assert.True(wallet.Where(t => t.WorkerId == r.WorkerId).Sum(t => t.Amount) >= r.Amount);

            // Du moi trang thai, >= 3 nhan vien da duyet, co danh gia hien + an
            Assert.Equal(Enum.GetValues<BookingStatus>().Order(), bookings.Select(b => b.Status).Distinct().Order());
            Assert.Equal(3, workers.Count(w => w.ApprovalStatus == WorkerApprovalStatus.Approved));
            Assert.Equal(1, workers.Count(w => w.ApprovalStatus == WorkerApprovalStatus.Pending));
            Assert.Contains(bookings, b => b.Review is { IsVisible: true });
            Assert.Contains(bookings, b => b.Review is { IsVisible: false });

            foreach (var b in bookings)
            {
                // Lich su lien mach, khong nam o tuong lai, dong cuoi = trang thai hien tai
                var history = b.StatusHistories.OrderBy(h => h.Id).ToList();
                Assert.Null(history[0].OldStatus);
                for (var i = 1; i < history.Count; i++)
                {
                    Assert.Equal(history[i - 1].NewStatus, history[i].OldStatus);
                    Assert.True(history[i - 1].CreatedAt < history[i].CreatedAt);
                }
                Assert.Equal(b.Status, history[^1].NewStatus);
                Assert.All(history, h => Assert.True(h.CreatedAt <= now));
                Assert.True(b.UpdatedAt <= now);

                if (b.Status == BookingStatus.Pending) Assert.True(b.ExpiresAt > now);
                if (b.AcceptedAt is { } accepted) Assert.True(accepted < b.ExpiresAt);
                if (b.WorkerId is { } id) Assert.Contains(workers.Single(w => w.UserId == id).Areas, a => a.DistrictId == b.DistrictId);
            }

            // Khach van dat them duoc khi demo (gioi han 5 don cho)
            Assert.All(bookings.Where(b => b.Status == BookingStatus.Pending).GroupBy(b => b.CustomerId),
                g => Assert.True(g.Count() < Options.MaxPendingBookingsPerCustomer));

            foreach (var w in workers)
            {
                var mine = bookings.Where(b => b.WorkerId == w.UserId).ToList();
                var jobs = mine.Where(b => b.Status != BookingStatus.Cancelled).OrderBy(b => b.ScheduledStart).ToList();
                for (var i = 1; i < jobs.Count; i++)
                    Assert.False(BookingRules.Overlaps(jobs[i - 1].ScheduledStart, jobs[i - 1].ScheduledEnd,
                        jobs[i].ScheduledStart, jobs[i].ScheduledEnd, Options));

                var visible = mine.Where(b => b.Review is { IsVisible: true }).Select(b => b.Review!.Rating).ToList();
                Assert.Equal(mine.Count(b => b.Status == BookingStatus.Completed), w.CompletedCount);
                Assert.Equal(visible.Count, w.ReviewCount);
                Assert.Equal(visible.Count == 0 ? 0 : Math.Round((decimal)visible.Average(), 2, MidpointRounding.AwayFromZero), w.AvgRating);
            }
            Assert.Equal(1, workers.Sum(w => w.CancelledByWorkerCount));

            // Co viec bam "Bat dau" duoc ngay (D45)
            Assert.Contains(bookings, b => b.Status == BookingStatus.Confirmed && BookingRules.StartAvailableAt(b.ScheduledStart, Options) <= now);
        });
    }

    [Fact]
    public async Task Seed_Twice_WithoutReset_DoesNothing()
    {
        await SeedAsync(DateTime.UtcNow);
        var before = await SnapshotAsync();

        Assert.False((await SeedAsync(DateTime.UtcNow, reset: false)).Created);

        Assert.Equal(before, await SnapshotAsync());
    }

    [Fact]
    public async Task Reset_RestoresDemo_AndKeepsOtherData()
    {
        await SeedAsync(DateTime.UtcNow);
        var demoCount = (await SnapshotAsync()).Count;

        // Nguoi that: khach dat don, nhan vien that lam va bo nhan don cua khach demo
        var flow = new BookingFlow(_factory, _client);
        var (customerToken, customerId) = await flow.UserAsync("Customer");
        var (workerToken, workerId) = await flow.ApprovedWorkerAsync(9);
        var serviceId = await flow.ServiceAsync();
        var realBooking = await flow.BookingAsync(customerToken, serviceId, 9, BookingFlow.Start(9, 5));
        await flow.AcceptAsync(workerToken, realBooking);

        var demoCustomer = await LoginAsync("khach1");
        var demoBooking = await flow.BookingAsync(demoCustomer, serviceId, 9, BookingFlow.Start(14, 6));
        await flow.AcceptAsync(workerToken, demoBooking);
        Assert.Equal(HttpStatusCode.NoContent, (await flow.ActAsync(workerToken, demoBooking, "release")).StatusCode);

        // Buoi demo truoc da duyet nhanvien4 va tat mot dich vu
        await _factory.WithDbAsync(async db =>
        {
            (await db.WorkerProfiles.SingleAsync(w => w.User.Email == "nhanvien4" + DemoSeeder.EmailDomain)).ApprovalStatus = WorkerApprovalStatus.Approved;
            (await db.Services.SingleAsync(s => s.Name == "Dọn nhà theo giờ")).IsActive = false;
            await db.SaveChangesAsync();
        });

        Assert.True((await SeedAsync(DateTime.UtcNow)).Created);

        await _factory.WithDbAsync(async db =>
        {
            Assert.Equal(demoCount, await DemoBookings(db).CountAsync());
            Assert.Equal(7, await db.Users.CountAsync(u => u.Email.EndsWith(DemoSeeder.EmailDomain)));
            Assert.Equal(WorkerApprovalStatus.Pending,
                (await db.WorkerProfiles.SingleAsync(w => w.User.Email == "nhanvien4" + DemoSeeder.EmailDomain)).ApprovalStatus);
            Assert.True((await db.Services.SingleAsync(s => s.Name == "Dọn nhà theo giờ")).IsActive);

            // Du lieu cua nguoi that con nguyen; lan bo nhan don demo (da xoa) khong con tinh
            var real = await db.Bookings.Include(b => b.StatusHistories).SingleAsync(b => b.Id == realBooking);
            Assert.Equal((customerId, workerId, BookingStatus.Confirmed, 2),
                (real.CustomerId, real.WorkerId!.Value, real.Status, real.StatusHistories.Count));
            Assert.Equal(0, (await db.WorkerProfiles.SingleAsync(w => w.UserId == workerId)).CancelledByWorkerCount);
            Assert.True(await db.Services.AnyAsync(s => s.Id == serviceId));
        });
    }

    [Fact]
    public async Task DemoAccounts_CanUseTheApi()
    {
        await SeedAsync(DateTime.UtcNow);

        // Hai nhan vien cung thay it nhat mot viec giong nhau (demo nhan viec cung luc)
        var jobs1 = await JobIdsAsync(await LoginAsync("nhanvien1"));
        var jobs2 = await JobIdsAsync(await LoginAsync("nhanvien2"));
        Assert.NotEmpty(jobs1.Intersect(jobs2));

        // nhanvien1 bat dau duoc viec da toi gio
        var token = await LoginAsync("nhanvien1");
        var ready = await _factory.WithDbAsync(db => DemoBookings(db)
            .Where(b => b.Worker!.User.Email == "nhanvien1" + DemoSeeder.EmailDomain && b.Status == BookingStatus.Confirmed)
            .OrderBy(b => b.ScheduledStart).Select(b => b.Id).FirstAsync());
        var flow = new BookingFlow(_factory, _client);
        Assert.Equal(HttpStatusCode.OK, (await flow.ActAsync(token, ready, "start")).StatusCode);

        // khach1 con mot don hoan thanh chua danh gia
        var customer = await LoginAsync("khach1");
        var toReview = await _factory.WithDbAsync(db => DemoBookings(db)
            .Where(b => b.Customer.Email == "khach1" + DemoSeeder.EmailDomain && b.Status == BookingStatus.Completed && b.Review == null)
            .Select(b => b.Id).SingleAsync());
        Assert.Equal(HttpStatusCode.Created,
            (await _client.SendAsync(HttpMethod.Post, $"/api/v1/bookings/{toReview}/review", customer, new { rating = 5 })).StatusCode);
    }

    private static IQueryable<Booking> DemoBookings(AppDbContext db) =>
        db.Bookings.Where(b => b.Customer.Email.EndsWith(DemoSeeder.EmailDomain));

    private Task<List<string>> SnapshotAsync() =>
        _factory.WithDbAsync(db => DemoBookings(db).OrderBy(b => b.Id).Select(b => b.BookingCode + b.Status).ToListAsync());

    private async Task<string> LoginAsync(string name)
    {
        var res = await _client.LoginAsync(name + DemoSeeder.EmailDomain, Password);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.ReadJsonAsync()).GetProperty("accessToken").GetString()!;
    }

    private async Task<List<int>> JobIdsAsync(string token)
    {
        var res = await _client.SendAsync(HttpMethod.Get, "/api/v1/jobs", token);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.ReadJsonAsync()).GetProperty("items").EnumerateArray().Select(j => j.GetProperty("id").GetInt32()).ToList();
    }
}
