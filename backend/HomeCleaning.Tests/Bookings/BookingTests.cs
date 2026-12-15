using System.Net;
using System.Text.Json;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using HomeCleaning.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static HomeCleaning.Tests.Infrastructure.TestHelpers;

namespace HomeCleaning.Tests.Bookings;

/// <summary>AC BK-1 ... BK-7, BK-9 ... BK-12 (S4): khach dat, xem, huy don. Khach khong chon nhan vien (D40-D42).</summary>
[Collection("api")]
public class BookingTests
{
    private const string Url = "/api/v1/bookings";
    private static readonly TimeSpan Vn = TimeSpan.FromHours(7);

    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;

    public BookingTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ---------- helpers ----------

    /// <summary>Gio VN cua ngay kia (luon hop le: > 3h va < 30 ngay).</summary>
    private static string Start(int hour = 9, int minute = 0, int daysAhead = 2)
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

    private Task<(string Token, int Id)> NewCustomerAsync() => NewUserAsync("Customer");

    /// <summary>Tao dich vu truc tiep trong DB (mac dinh: 100.000 d/gio, 2-8 gio).</summary>
    private Task<int> CreateServiceAsync(PricingType type = PricingType.PerHour, decimal price = 100_000, int minutes = 60,
        decimal? min = 2, decimal? max = 8, bool active = true, bool categoryActive = true) =>
        _factory.WithDbAsync(async db =>
        {
            var categoryId = 1;
            if (!categoryActive)
            {
                var cat = new Category { Name = "DM tắt " + Guid.NewGuid().ToString("N")[..6], IsActive = false, CreatedAt = DateTime.UtcNow };
                db.Categories.Add(cat);
                await db.SaveChangesAsync();
                categoryId = cat.Id;
            }
            var s = new Service
            {
                CategoryId = categoryId, Name = "Dịch vụ test " + Guid.NewGuid().ToString("N")[..6], Description = "Mô tả",
                PricingType = type, Price = price, DurationMinutes = minutes,
                MinQuantity = type == PricingType.Fixed ? null : min, MaxQuantity = type == PricingType.Fixed ? null : max,
                IsActive = active, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            };
            db.Services.Add(s);
            await db.SaveChangesAsync();
            return s.Id;
        });

    private static object Body(int serviceId, string? start = null, decimal? quantity = 2, int districtId = 1,
        string paymentMethod = "Cash") => new
    {
        serviceId, districtId, scheduledStart = start ?? Start(), quantity,
        addressDetail = "Số 1 ngõ 2 phố Test", contactName = "Nguyễn Văn Khách", contactPhone = ValidPhone,
        note = "Có nuôi mèo", paymentMethod
    };

    private Task<HttpResponseMessage> CreateAsync(string token, object body) =>
        _client.SendAsync(HttpMethod.Post, Url, token, body);

    private async Task<JsonElement> CreateOkAsync(string token, int serviceId, string? start = null, string paymentMethod = "Cash")
    {
        var res = await CreateAsync(token, Body(serviceId, start, paymentMethod: paymentMethod));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return await res.ReadJsonAsync();
    }

    /// <summary>Gia lap nhan vien da nhan don (S5 chua co API nhan don): dat truc tiep trong DB.</summary>
    private async Task<(int WorkerId, string WorkerPhone)> AssignWorkerAsync(int bookingId, DateTime? newStartUtc = null)
    {
        var (_, workerId) = await NewUserAsync("Worker");
        await _factory.WithDbAsync(async db =>
        {
            var profile = await db.WorkerProfiles.SingleAsync(w => w.UserId == workerId);
            profile.BankInfo = "Vietcombank 0123456789 - Nguyen Van Tho";
            profile.ApprovalStatus = WorkerApprovalStatus.Approved;

            var b = await db.Bookings.SingleAsync(x => x.Id == bookingId);
            b.WorkerId = workerId;
            b.AcceptedAt = DateTime.UtcNow;
            b.Status = BookingStatus.Confirmed;
            if (newStartUtc is { } start)
            {
                var length = b.ScheduledEnd - b.ScheduledStart;
                b.ScheduledStart = start;
                b.ScheduledEnd = start + length;
            }
            await db.SaveChangesAsync();
        });
        return (workerId, ValidPhone);
    }

    // ---------- BK-1, BK-10: tao don ----------

    [Fact]
    public async Task BK1_Create_IsPending_WithoutWorker_ServerPrice()
    {
        var (token, customerId) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync();

        var res = await CreateAsync(token, Body(serviceId, Start(9), quantity: 2.5m));

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        Assert.NotNull(res.Headers.Location);
        var json = await res.ReadJsonAsync();
        Assert.Equal("Pending", json.GetProperty("status").GetString());
        Assert.Equal(250_000m, json.GetProperty("totalPrice").GetDecimal());
        Assert.Equal(100_000m, json.GetProperty("unitPrice").GetDecimal());
        Assert.Equal(2.5m, json.GetProperty("quantity").GetDecimal());
        Assert.Matches(@"^HC\d{6}-[A-HJ-NP-Z2-9]{4}$", json.GetProperty("bookingCode").GetString());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("worker").ValueKind);
        Assert.True(json.GetProperty("canCancel").GetBoolean());

        var history = json.GetProperty("history");
        Assert.Equal(1, history.GetArrayLength());
        Assert.Equal(JsonValueKind.Null, history[0].GetProperty("oldStatus").ValueKind);
        Assert.Equal("Pending", history[0].GetProperty("newStatus").GetString());
        Assert.Equal("Customer", history[0].GetProperty("changedByRole").GetString());

        var id = json.GetProperty("id").GetInt32();
        var saved = await _factory.WithDbAsync(db => db.Bookings.AsNoTracking().SingleAsync(b => b.Id == id));
        Assert.Null(saved.WorkerId);
        Assert.Equal(customerId, saved.CustomerId);
        Assert.Equal(TimeSpan.FromMinutes(150), saved.ScheduledEnd - saved.ScheduledStart);
        Assert.True(saved.ExpiresAt <= DateTime.UtcNow.AddHours(24).AddMinutes(1));
        Assert.Equal(PaymentStatus.Unpaid, saved.PaymentStatus);
    }

    [Fact]
    public async Task BK10_Create_IgnoresWorkerId_Price_CustomerId()
    {
        var (token, customerId) = await NewCustomerAsync();
        var (_, otherWorkerId) = await NewUserAsync("Worker");
        var serviceId = await CreateServiceAsync(PricingType.Fixed, price: 300_000, minutes: 120);

        var res = await CreateAsync(token, new
        {
            serviceId, districtId = 2, scheduledStart = Start(14), quantity = (decimal?)null,
            addressDetail = "Số 9 phố Test", contactName = "Khách", contactPhone = ValidPhone, paymentMethod = "BankTransfer",
            workerId = otherWorkerId, totalPrice = 1, unitPrice = 1, customerId = 999999, status = "Completed"
        });

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var json = await res.ReadJsonAsync();
        Assert.Equal(300_000m, json.GetProperty("totalPrice").GetDecimal());
        Assert.Equal("Pending", json.GetProperty("status").GetString());
        var id = json.GetProperty("id").GetInt32();
        var saved = await _factory.WithDbAsync(db => db.Bookings.AsNoTracking().SingleAsync(b => b.Id == id));
        Assert.Null(saved.WorkerId);
        Assert.Equal(customerId, saved.CustomerId);
        Assert.Equal(1m, saved.Quantity);
    }

    [Fact]
    public async Task Create_MissingFields_IsValidationFailed()
    {
        var (token, _) = await NewCustomerAsync();
        var res = await CreateAsync(token, new { serviceId = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await res.ReadCodeAsync());
        var errors = (await res.ReadJsonAsync()).GetProperty("errors");
        foreach (var field in new[] { "ScheduledStart", "DistrictId", "AddressDetail", "ContactName", "ContactPhone", "PaymentMethod" })
            Assert.True(errors.TryGetProperty(field, out _), "Thiếu lỗi cho " + field);
    }

    [Fact]
    public async Task Create_UnknownDistrict_IsValidationFailed()
    {
        var (token, _) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync();

        var res = await CreateAsync(token, Body(serviceId, districtId: 9999));

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await res.ReadCodeAsync());
    }

    // ---------- BK-2, BK-12: gio ----------

    [Theory]
    [InlineData(9, 10, 2)]    // BK-12: khong theo moc 30 phut
    [InlineData(5, 30, 2)]    // truoc 06:00
    [InlineData(20, 0, 2)]    // 20:00 + 2 gio > 21:00
    [InlineData(9, 0, 31)]    // qua 30 ngay
    [InlineData(9, 0, -1)]    // da qua
    public async Task BK2_BK12_BadTime_IsTimeInvalid(int hour, int minute, int daysAhead)
    {
        var (token, _) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync();

        var res = await CreateAsync(token, Body(serviceId, Start(hour, minute, daysAhead)));

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("BOOKING_TIME_INVALID", await res.ReadCodeAsync());
        Assert.False(string.IsNullOrEmpty((await res.ReadJsonAsync()).GetProperty("title").GetString()));
    }

    // ---------- BK-3: so luong ----------

    [Fact]
    public async Task BK3_QuantityOutOfRange_IsQuantityInvalid()
    {
        var (token, _) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync();

        var res = await CreateAsync(token, Body(serviceId, quantity: 9));

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("BOOKING_QUANTITY_INVALID", await res.ReadCodeAsync());
    }

    [Fact]
    public async Task BK3_FixedWithQuantityTwo_IsQuantityInvalid()
    {
        var (token, _) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync(PricingType.Fixed, price: 300_000, minutes: 120);

        var res = await CreateAsync(token, Body(serviceId, quantity: 2));

        Assert.Equal("BOOKING_QUANTITY_INVALID", await res.ReadCodeAsync());
    }

    // ---------- BK-4: dich vu ----------

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task BK4_InactiveServiceOrCategory_IsNotAvailable(bool serviceActive, bool categoryActive)
    {
        var (token, _) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync(active: serviceActive, categoryActive: categoryActive);

        var res = await CreateAsync(token, Body(serviceId));

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("SERVICE_NOT_AVAILABLE", await res.ReadCodeAsync());
    }

    [Fact]
    public async Task Create_UnknownService_Is404()
    {
        var (token, _) = await NewCustomerAsync();
        var res = await CreateAsync(token, Body(999999));
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    // ---------- BK-5: gioi han don cho ----------

    [Fact]
    public async Task BK5_SixthPendingBooking_IsLimitReached()
    {
        var (token, _) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync();
        for (var i = 0; i < 5; i++)
            await CreateOkAsync(token, serviceId, Start(8 + i));

        var res = await CreateAsync(token, Body(serviceId, Start(15)));
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("BOOKING_LIMIT_REACHED", await res.ReadCodeAsync());

        // Huy 1 don -> dat lai duoc
        var list = await (await _client.SendAsync(HttpMethod.Get, Url, token)).ReadJsonAsync();
        var firstId = list.GetProperty("items")[0].GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(HttpMethod.Patch, $"{Url}/{firstId}/cancel", token, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await CreateAsync(token, Body(serviceId, Start(15)))).StatusCode);
    }

    // ---------- BK-9: tinh thu ----------

    [Fact]
    public async Task BK9_Quote_ReturnsTotal_AndSavesNothing()
    {
        var (token, customerId) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync(PricingType.PerSqm, price: 15_000, minutes: 2, min: 20, max: 300);

        var res = await _client.SendAsync(HttpMethod.Post, $"{Url}/quote", token,
            new { serviceId, scheduledStart = Start(9), quantity = 45 });

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var json = await res.ReadJsonAsync();
        Assert.Equal(675_000m, json.GetProperty("totalPrice").GetDecimal());
        Assert.Equal(90, json.GetProperty("durationMinutes").GetInt32());
        var start = json.GetProperty("scheduledStart").GetDateTime();
        var end = json.GetProperty("scheduledEnd").GetDateTime();
        Assert.Equal(TimeSpan.FromMinutes(90), end - start);
        Assert.True(json.TryGetProperty("expiresAt", out _));
        Assert.Equal(0, await _factory.WithDbAsync(db => db.Bookings.CountAsync(b => b.CustomerId == customerId)));

        var bad = await _client.SendAsync(HttpMethod.Post, $"{Url}/quote", token,
            new { serviceId, scheduledStart = Start(9, 15), quantity = 45 });
        Assert.Equal("BOOKING_TIME_INVALID", await bad.ReadCodeAsync());
    }

    // ---------- Phan quyen ----------

    [Fact]
    public async Task Bookings_RequireCustomerRole()
    {
        var (workerToken, _) = await NewUserAsync("Worker");
        var serviceId = await CreateServiceAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(HttpMethod.Get, Url, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await CreateAsync(workerToken, Body(serviceId))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(HttpMethod.Get, Url, workerToken)).StatusCode);
    }

    // ---------- Xem don (BK-6, BK-11) ----------

    [Fact]
    public async Task List_OnlyOwnBookings_FilterByStatus()
    {
        var (token, _) = await NewCustomerAsync();
        var (otherToken, _) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync();
        var a = await CreateOkAsync(token, serviceId, Start(8));
        var b = await CreateOkAsync(token, serviceId, Start(12));
        await CreateOkAsync(otherToken, serviceId, Start(10));
        await _client.SendAsync(HttpMethod.Patch, $"{Url}/{a.GetProperty("id").GetInt32()}/cancel", token, new { reason = "Đổi lịch" });

        var all = await (await _client.SendAsync(HttpMethod.Get, Url, token)).ReadJsonAsync();
        Assert.Equal(2, all.GetProperty("total").GetInt32());
        Assert.Equal(b.GetProperty("id").GetInt32(), all.GetProperty("items")[0].GetProperty("id").GetInt32()); // moi nhat truoc
        Assert.False(string.IsNullOrEmpty(all.GetProperty("items")[0].GetProperty("districtName").GetString()));

        var pending = await (await _client.SendAsync(HttpMethod.Get, $"{Url}?status=Pending", token)).ReadJsonAsync();
        Assert.Equal(1, pending.GetProperty("total").GetInt32());
        Assert.Equal("Pending", pending.GetProperty("items")[0].GetProperty("status").GetString());
    }

    [Fact]
    public async Task BK6_OtherCustomersBooking_Is404()
    {
        var (token, _) = await NewCustomerAsync();
        var (otherToken, _) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync();
        var id = (await CreateOkAsync(token, serviceId)).GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(HttpMethod.Get, $"{Url}/{id}", otherToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(HttpMethod.Get, $"{Url}/{id}/history", otherToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.SendAsync(HttpMethod.Patch, $"{Url}/{id}/cancel", otherToken, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.SendAsync(HttpMethod.Get, $"{Url}/999999", token)).StatusCode);

        var stillPending = await _factory.WithDbAsync(db => db.Bookings.Where(b => b.Id == id).Select(b => b.Status).SingleAsync());
        Assert.Equal(BookingStatus.Pending, stillPending);
    }

    [Fact]
    public async Task BK11_WorkerInfo_OnlyAfterAccepted_TransferGoesToPlatform()
    {
        var (token, _) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync();
        var cash = (await CreateOkAsync(token, serviceId, Start(8))).GetProperty("id").GetInt32();
        var transfer = (await CreateOkAsync(token, serviceId, Start(12), paymentMethod: "BankTransfer")).GetProperty("id").GetInt32();

        // Pending: chua ai nhan -> khong co thong tin nhan vien
        var pending = await (await _client.SendAsync(HttpMethod.Get, $"{Url}/{transfer}", token)).ReadJsonAsync();
        Assert.Equal(JsonValueKind.Null, pending.GetProperty("worker").ValueKind);
        Assert.Equal(JsonValueKind.Null, pending.GetProperty("workerName").ValueKind);
        Assert.Equal(JsonValueKind.Null, pending.GetProperty("transferBankInfo").ValueKind);

        await AssignWorkerAsync(cash);
        await AssignWorkerAsync(transfer);

        var cashJson = await (await _client.SendAsync(HttpMethod.Get, $"{Url}/{cash}", token)).ReadJsonAsync();
        var cashWorker = cashJson.GetProperty("worker");
        Assert.Equal("Nguyễn Văn Test", cashWorker.GetProperty("fullName").GetString());
        Assert.Equal(ValidPhone, cashWorker.GetProperty("phone").GetString());
        Assert.Equal(JsonValueKind.Null, cashJson.GetProperty("transferBankInfo").ValueKind);

        // D56: tai khoan HomeClean, khong phai tai khoan cua nhan vien
        var transferJson = await (await _client.SendAsync(HttpMethod.Get, $"{Url}/{transfer}", token)).ReadJsonAsync();
        Assert.Contains("HOMECLEAN", transferJson.GetProperty("transferBankInfo").GetString());
        Assert.False(transferJson.GetProperty("worker").TryGetProperty("bankInfo", out _));

        var list = await (await _client.SendAsync(HttpMethod.Get, $"{Url}?status=Confirmed", token)).ReadJsonAsync();
        Assert.Equal("Nguyễn Văn Test", list.GetProperty("items")[0].GetProperty("workerName").GetString());
    }

    // ---------- Huy don (BK-3 chuc nang, BK-7) ----------

    [Fact]
    public async Task Cancel_Pending_WritesHistory_AndCannotCancelTwice()
    {
        var (token, customerId) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync();
        var id = (await CreateOkAsync(token, serviceId)).GetProperty("id").GetInt32();

        var res = await _client.SendAsync(HttpMethod.Patch, $"{Url}/{id}/cancel", token, new { reason = "Bận việc đột xuất" });

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var json = await res.ReadJsonAsync();
        Assert.Equal("Cancelled", json.GetProperty("status").GetString());
        Assert.Equal("Customer", json.GetProperty("cancelledBy").GetString());
        Assert.Equal("Bận việc đột xuất", json.GetProperty("cancelReason").GetString());
        Assert.False(json.GetProperty("canCancel").GetBoolean());

        var history = await (await _client.SendAsync(HttpMethod.Get, $"{Url}/{id}/history", token)).ReadJsonAsync();
        Assert.Equal(2, history.GetArrayLength());
        Assert.Equal("Pending", history[1].GetProperty("oldStatus").GetString());
        Assert.Equal("Cancelled", history[1].GetProperty("newStatus").GetString());
        var actor = await _factory.WithDbAsync(db => db.BookingStatusHistories
            .Where(h => h.BookingId == id && h.NewStatus == BookingStatus.Cancelled).Select(h => h.ChangedByUserId).SingleAsync());
        Assert.Equal(customerId, actor);

        var again = await _client.SendAsync(HttpMethod.Patch, $"{Url}/{id}/cancel", token, new { });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("BOOKING_INVALID_TRANSITION", await again.ReadCodeAsync());
    }

    [Fact]
    public async Task Cancel_WithoutBody_IsAllowed()
    {
        var (token, _) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync();
        var id = (await CreateOkAsync(token, serviceId)).GetProperty("id").GetInt32();

        var res = await _client.SendAsync(HttpMethod.Patch, $"{Url}/{id}/cancel", token);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await res.ReadJsonAsync()).GetProperty("cancelReason").ValueKind);
    }

    [Fact]
    public async Task Cancel_Confirmed_MoreThan4h_IsAllowed()
    {
        var (token, _) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync();
        var id = (await CreateOkAsync(token, serviceId)).GetProperty("id").GetInt32();
        await AssignWorkerAsync(id);

        var detail = await (await _client.SendAsync(HttpMethod.Get, $"{Url}/{id}", token)).ReadJsonAsync();
        Assert.True(detail.GetProperty("canCancel").GetBoolean());

        var res = await _client.SendAsync(HttpMethod.Patch, $"{Url}/{id}/cancel", token, new { });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("Cancelled", (await res.ReadJsonAsync()).GetProperty("status").GetString());
    }

    [Fact]
    public async Task BK7_Cancel_Confirmed_LessThan4h_IsTooLate()
    {
        var (token, _) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync();
        var id = (await CreateOkAsync(token, serviceId)).GetProperty("id").GetInt32();
        await AssignWorkerAsync(id, newStartUtc: DateTime.UtcNow.AddHours(2));

        var detail = await (await _client.SendAsync(HttpMethod.Get, $"{Url}/{id}", token)).ReadJsonAsync();
        Assert.False(detail.GetProperty("canCancel").GetBoolean());

        var res = await _client.SendAsync(HttpMethod.Patch, $"{Url}/{id}/cancel", token, new { });
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("BOOKING_CANCEL_TOO_LATE", await res.ReadCodeAsync());
        var status = await _factory.WithDbAsync(db => db.Bookings.Where(b => b.Id == id).Select(b => b.Status).SingleAsync());
        Assert.Equal(BookingStatus.Confirmed, status);
    }

    [Fact]
    public async Task Cancel_InProgress_IsInvalidTransition()
    {
        var (token, _) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync();
        var id = (await CreateOkAsync(token, serviceId)).GetProperty("id").GetInt32();
        await AssignWorkerAsync(id);
        await _factory.WithDbAsync(async db =>
        {
            var b = await db.Bookings.SingleAsync(x => x.Id == id);
            b.Status = BookingStatus.InProgress;
            await db.SaveChangesAsync();
        });

        var res = await _client.SendAsync(HttpMethod.Patch, $"{Url}/{id}/cancel", token, new { });

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("BOOKING_INVALID_TRANSITION", await res.ReadCodeAsync());
    }

    [Fact]
    public async Task Cancel_ReasonTooLong_IsValidationFailed()
    {
        var (token, _) = await NewCustomerAsync();
        var serviceId = await CreateServiceAsync();
        var id = (await CreateOkAsync(token, serviceId)).GetProperty("id").GetInt32();

        var res = await _client.SendAsync(HttpMethod.Patch, $"{Url}/{id}/cancel", token, new { reason = new string('a', 501) });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await res.ReadCodeAsync());
    }
}
