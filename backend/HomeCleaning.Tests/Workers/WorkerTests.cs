using System.Net;
using System.Text.Json;
using HomeCleaning.Core.Enums;
using HomeCleaning.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static HomeCleaning.Tests.Infrastructure.TestHelpers;

namespace HomeCleaning.Tests.Workers;

/// <summary>AC WP-1 ... WP-7 (S2): ho so nhan vien, khu vuc, Admin duyet nhan vien (D35) + phan trang (D36).</summary>
[Collection("api")]
public class WorkerTests
{
    private const string ProfileUrl = "/api/v1/workers/me/profile";
    private const string AdminUrl = "/api/v1/admin/workers";
    private const string ValidIntro = "Tôi có 3 năm kinh nghiệm dọn dẹp nhà cửa, cẩn thận và đúng giờ.";

    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;

    public WorkerTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ---------- helpers ----------
    private async Task<(string Token, int Id, string Email)> NewWorkerAsync()
    {
        var email = NewEmail();
        var token = await _client.RegisterAndLoginAsync("Worker", email);
        var id = await _factory.WithDbAsync(db => db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync());
        return (token, id, email);
    }

    private async Task<string> AdminTokenAsync()
    {
        var email = await CreateAdminAsync(_factory);
        var res = await _client.LoginAsync(email);
        res.EnsureSuccessStatusCode();
        return (await res.ReadJsonAsync()).GetProperty("accessToken").GetString()!;
    }

    private Task<HttpResponseMessage> PutProfileAsync(string token, string intro = ValidIntro, params int[] districtIds) =>
        _client.SendAsync(HttpMethod.Put, ProfileUrl, token, new
        {
            introduction = intro,
            experienceYears = 3,
            bankInfo = "Vietcombank 0123456789 - Nguyen Van Test",
            districtIds = districtIds.Length == 0 ? new[] { 1, 2 } : districtIds
        });

    private Task<HttpResponseMessage> AdminActionAsync(string adminToken, int id, string action, string? reason = null) =>
        _client.SendAsync(HttpMethod.Patch, $"{AdminUrl}/{id}/{action}", adminToken,
            reason is null ? null : new { reason });

    private static int[] DistrictIds(JsonElement profile) =>
        profile.GetProperty("districts").EnumerateArray().Select(d => d.GetProperty("id").GetInt32()).ToArray();

    // ---------- Catalog ----------
    [Fact]
    public async Task Catalog_Categories_And_Districts_ArePublic()
    {
        var cats = await _client.GetAsync("/api/v1/categories");
        Assert.Equal(HttpStatusCode.OK, cats.StatusCode);
        // Test khac co the tao them danh muc trong cung DB -> chi kiem tra 5 danh muc seed van co
        var catIds = (await cats.ReadJsonAsync()).EnumerateArray().Select(c => c.GetProperty("id").GetInt32()).ToList();
        Assert.Subset(catIds.ToHashSet(), new HashSet<int> { 1, 2, 3, 4, 5 });

        var districts = await _client.GetAsync("/api/v1/districts");
        Assert.Equal(HttpStatusCode.OK, districts.StatusCode);
        var list = await districts.ReadJsonAsync();
        Assert.Equal(12, list.GetArrayLength());
        Assert.False(string.IsNullOrEmpty(list[0].GetProperty("name").GetString()));
    }

    // ---------- Ho so cua nhan vien ----------
    [Fact]
    public async Task NewWorker_Profile_IsPending_And_Incomplete()
    {
        var (token, id, _) = await NewWorkerAsync();

        var res = await _client.SendAsync(HttpMethod.Get, ProfileUrl, token);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var json = await res.ReadJsonAsync();
        Assert.Equal(id, json.GetProperty("userId").GetInt32());
        Assert.Equal("Pending", json.GetProperty("approvalStatus").GetString());
        Assert.False(json.GetProperty("isProfileComplete").GetBoolean());
        Assert.Equal(0, json.GetProperty("districts").GetArrayLength());
    }

    [Fact]
    public async Task UpdateProfile_SyncsAreas_And_RemovesDuplicates()
    {
        var (token, id, _) = await NewWorkerAsync();

        var first = await PutProfileAsync(token, ValidIntro, 1, 2, 2, 3);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var json = await first.ReadJsonAsync();
        Assert.Equal(new[] { 1, 2, 3 }, DistrictIds(json));
        Assert.True(json.GetProperty("isProfileComplete").GetBoolean());
        Assert.Equal(3, json.GetProperty("experienceYears").GetInt32());

        var second = await PutProfileAsync(token, ValidIntro, 3, 4);
        Assert.Equal(new[] { 3, 4 }, DistrictIds(await second.ReadJsonAsync()));

        var inDb = await _factory.WithDbAsync(db =>
            db.WorkerAreas.Where(a => a.WorkerId == id).OrderBy(a => a.DistrictId).Select(a => a.DistrictId).ToListAsync());
        Assert.Equal(new[] { 3, 4 }, inDb);
    }

    // ---------- WP-1 ----------
    [Fact]
    public async Task WP1_ShortIntroduction_Returns400()
    {
        var (token, _, _) = await NewWorkerAsync();

        var res = await PutProfileAsync(token, "Quá ngắn");

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var json = await res.ReadJsonAsync();
        Assert.Equal("VALIDATION_FAILED", json.GetProperty("code").GetString());
        Assert.True(json.GetProperty("errors").TryGetProperty("Introduction", out _));
    }

    [Fact]
    public async Task WP1_NoDistrict_Returns400()
    {
        var (token, _, _) = await NewWorkerAsync();

        var res = await _client.SendAsync(HttpMethod.Put, ProfileUrl, token,
            new { introduction = ValidIntro, experienceYears = 1, districtIds = Array.Empty<int>() });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await res.ReadCodeAsync());
    }

    [Fact]
    public async Task WP1_UnknownDistrict_Returns400_And_NothingSaved()
    {
        var (token, id, _) = await NewWorkerAsync();

        var res = await PutProfileAsync(token, ValidIntro, 1, 9999);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await res.ReadCodeAsync());
        Assert.Equal(0, await _factory.WithDbAsync(db => db.WorkerAreas.CountAsync(a => a.WorkerId == id)));
    }

    // ---------- WP-2 ----------
    [Fact]
    public async Task WP2_RejectOrSuspend_WithoutReason_Returns400()
    {
        var admin = await AdminTokenAsync();
        var (token, id, _) = await NewWorkerAsync();
        await PutProfileAsync(token);

        var missing = await _client.SendAsync(HttpMethod.Patch, $"{AdminUrl}/{id}/reject", admin, new { });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await missing.ReadCodeAsync());

        var empty = await AdminActionAsync(admin, id, "reject", "   ");
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await empty.ReadCodeAsync());

        (await AdminActionAsync(admin, id, "approve")).EnsureSuccessStatusCode();
        var suspend = await AdminActionAsync(admin, id, "suspend", "");
        Assert.Equal(HttpStatusCode.BadRequest, suspend.StatusCode);

        var status = await _factory.WithDbAsync(db =>
            db.WorkerProfiles.Where(w => w.UserId == id).Select(w => w.ApprovalStatus).SingleAsync());
        Assert.Equal(WorkerApprovalStatus.Approved, status);
    }

    // ---------- WP-3 ----------
    [Fact]
    public async Task WP3_ApproveIncompleteProfile_Returns409()
    {
        var admin = await AdminTokenAsync();
        var (_, id, _) = await NewWorkerAsync();

        var res = await AdminActionAsync(admin, id, "approve");

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("WORKER_PROFILE_INCOMPLETE", await res.ReadCodeAsync());
    }

    [Fact]
    public async Task WP3_ApproveCompleteProfile_SetsApproved_And_ApprovedAt()
    {
        var admin = await AdminTokenAsync();
        var (token, id, _) = await NewWorkerAsync();
        await PutProfileAsync(token);

        var res = await AdminActionAsync(admin, id, "approve");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var json = await res.ReadJsonAsync();
        Assert.Equal("Approved", json.GetProperty("approvalStatus").GetString());
        Assert.NotEqual(JsonValueKind.Null, json.GetProperty("approvedAt").ValueKind);

        // Nhan vien thay ngay trang thai moi qua /auth/me
        var me = await _client.SendAsync(HttpMethod.Get, "/api/v1/auth/me", token);
        Assert.Equal("Approved", (await me.ReadJsonAsync()).GetProperty("workerApprovalStatus").GetString());
    }

    // ---------- WP-4 ----------
    [Fact]
    public async Task WP4_RejectedWorker_EditsProfile_BackToPending_KeepsReason()
    {
        var admin = await AdminTokenAsync();
        var (token, id, _) = await NewWorkerAsync();
        await PutProfileAsync(token);

        var reject = await AdminActionAsync(admin, id, "reject", "Phần giới thiệu chưa rõ ràng");
        Assert.Equal(HttpStatusCode.OK, reject.StatusCode);
        var rejected = await reject.ReadJsonAsync();
        Assert.Equal("Rejected", rejected.GetProperty("approvalStatus").GetString());
        Assert.Equal("Phần giới thiệu chưa rõ ràng", rejected.GetProperty("adminNote").GetString());

        var edit = await PutProfileAsync(token, ValidIntro + " Đã bổ sung thêm thông tin.");

        var json = await edit.ReadJsonAsync();
        Assert.Equal("Pending", json.GetProperty("approvalStatus").GetString());
        Assert.Equal("Phần giới thiệu chưa rõ ràng", json.GetProperty("adminNote").GetString());

        // Duoc duyet lai -> ly do cu bi xoa
        var approve = await AdminActionAsync(admin, id, "approve");
        Assert.Equal(JsonValueKind.Null, (await approve.ReadJsonAsync()).GetProperty("adminNote").ValueKind);
    }

    [Fact]
    public async Task ApprovedWorker_EditsProfile_StaysApproved()
    {
        var admin = await AdminTokenAsync();
        var (token, id, _) = await NewWorkerAsync();
        await PutProfileAsync(token);
        (await AdminActionAsync(admin, id, "approve")).EnsureSuccessStatusCode();

        var edit = await PutProfileAsync(token, ValidIntro, 5);

        Assert.Equal("Approved", (await edit.ReadJsonAsync()).GetProperty("approvalStatus").GetString());
    }

    // ---------- WP-5 ----------
    [Theory]
    [InlineData("Customer")]
    [InlineData("Worker")]
    public async Task WP5_NonAdmin_CallingAdminWorkers_Returns403(string accountType)
    {
        var token = await _client.RegisterAndLoginAsync(accountType, NewEmail());

        var list = await _client.SendAsync(HttpMethod.Get, AdminUrl, token);
        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal("AUTH_FORBIDDEN", await list.ReadCodeAsync());

        var approve = await _client.SendAsync(HttpMethod.Patch, $"{AdminUrl}/1/approve", token);
        Assert.Equal(HttpStatusCode.Forbidden, approve.StatusCode);
    }

    [Fact]
    public async Task AdminWorkers_WithoutToken_Returns401()
    {
        var res = await _client.GetAsync(AdminUrl);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        Assert.Equal("AUTH_REQUIRED", await res.ReadCodeAsync());
    }

    // ---------- WP-6 ----------
    [Fact]
    public async Task WP6_InvalidTransitions_Return409()
    {
        var admin = await AdminTokenAsync();
        var (token, id, _) = await NewWorkerAsync();
        await PutProfileAsync(token);

        // Pending: khong tam ngung / mo lai duoc
        await AssertInvalidAsync(await AdminActionAsync(admin, id, "suspend", "Vi phạm quy định"));
        await AssertInvalidAsync(await AdminActionAsync(admin, id, "reactivate"));

        (await AdminActionAsync(admin, id, "approve")).EnsureSuccessStatusCode();
        // Approved: khong duyet lai / tu choi duoc
        await AssertInvalidAsync(await AdminActionAsync(admin, id, "approve"));
        await AssertInvalidAsync(await AdminActionAsync(admin, id, "reject", "Không phù hợp"));

        var suspend = await AdminActionAsync(admin, id, "suspend", "Khách phản ánh nhiều lần");
        Assert.Equal("Suspended", (await suspend.ReadJsonAsync()).GetProperty("approvalStatus").GetString());
        await AssertInvalidAsync(await AdminActionAsync(admin, id, "approve"));

        var reactivate = await AdminActionAsync(admin, id, "reactivate");
        var json = await reactivate.ReadJsonAsync();
        Assert.Equal("Approved", json.GetProperty("approvalStatus").GetString());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("adminNote").ValueKind);

        static async Task AssertInvalidAsync(HttpResponseMessage res)
        {
            Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
            Assert.Equal("WORKER_INVALID_TRANSITION", await res.ReadCodeAsync());
        }
    }

    // ---------- WP-7 ----------
    [Fact]
    public async Task WP7_Customer_CallingWorkerProfile_Returns403()
    {
        var token = await _client.RegisterAndLoginAsync("Customer", NewEmail());

        var get = await _client.SendAsync(HttpMethod.Get, ProfileUrl, token);
        Assert.Equal(HttpStatusCode.Forbidden, get.StatusCode);

        var put = await PutProfileAsync(token);
        Assert.Equal(HttpStatusCode.Forbidden, put.StatusCode);
    }

    [Fact]
    public async Task WP7_Admin_ActingOnNonWorker_Returns404()
    {
        var admin = await AdminTokenAsync();
        var customerEmail = NewEmail();
        await _client.RegisterAndLoginAsync("Customer", customerEmail);
        var customerId = await _factory.WithDbAsync(db =>
            db.Users.Where(u => u.Email == customerEmail).Select(u => u.Id).SingleAsync());

        var approve = await AdminActionAsync(admin, customerId, "approve");
        Assert.Equal(HttpStatusCode.NotFound, approve.StatusCode);
        Assert.Equal("NOT_FOUND", await approve.ReadCodeAsync());

        var get = await _client.SendAsync(HttpMethod.Get, $"{AdminUrl}/999999", admin);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    // ---------- Danh sach + phan trang (D36) ----------
    [Fact]
    public async Task AdminList_FiltersByStatus_And_Search()
    {
        var admin = await AdminTokenAsync();
        var (token, id, email) = await NewWorkerAsync();
        await PutProfileAsync(token);

        var pending = await _client.SendAsync(HttpMethod.Get, $"{AdminUrl}?status=Pending&q={email}", admin);
        Assert.Equal(HttpStatusCode.OK, pending.StatusCode);
        var json = await pending.ReadJsonAsync();
        Assert.Equal(1, json.GetProperty("total").GetInt32());
        Assert.Equal(1, json.GetProperty("page").GetInt32());
        Assert.Equal(20, json.GetProperty("pageSize").GetInt32());
        var item = json.GetProperty("items")[0];
        Assert.Equal(id, item.GetProperty("userId").GetInt32());
        Assert.True(item.GetProperty("isProfileComplete").GetBoolean());
        Assert.Equal(2, item.GetProperty("districtNames").GetArrayLength());

        var approved = await _client.SendAsync(HttpMethod.Get, $"{AdminUrl}?status=Approved&q={email}", admin);
        Assert.Equal(0, (await approved.ReadJsonAsync()).GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("pageSize=51")]
    [InlineData("page=0")]
    [InlineData("status=Unknown")]
    public async Task AdminList_InvalidQuery_Returns400(string query)
    {
        var admin = await AdminTokenAsync();

        var res = await _client.SendAsync(HttpMethod.Get, $"{AdminUrl}?{query}", admin);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await res.ReadCodeAsync());
    }
}
