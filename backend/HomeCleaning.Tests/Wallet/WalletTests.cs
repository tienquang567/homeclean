using System.Net;
using System.Text.Json;
using HomeCleaning.Application.Wallet;
using HomeCleaning.Core.Enums;
using HomeCleaning.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static HomeCleaning.Tests.Infrastructure.TestHelpers;

namespace HomeCleaning.Tests.Wallet;

/// <summary>Vi nhan vien + hoa hong 5% (D56). Don trong test: 2 gio x 100.000 = 200.000 d -> hoa hong 10.000 d.</summary>
[Collection("api")]
public class WalletTests
{
    private const string Mine = "/api/v1/workers/me/wallet";
    private const string Admin = "/api/v1/admin/wallet";

    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;
    private readonly BookingFlow _flow;

    public WalletTests(TestApiFactory factory)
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

    private async Task<decimal> BalanceAsync(string token) => (await GetAsync(Mine, token)).GetProperty("balance").GetDecimal();

    private Task<HttpResponseMessage> RequestAsync(string token, string type, decimal amount) =>
        _client.SendAsync(HttpMethod.Post, $"{Mine}/requests", token, new { type, amount });

    private Task<HttpResponseMessage> ConfirmAsync(string admin, int bookingId) =>
        _client.SendAsync(HttpMethod.Patch, $"/api/v1/admin/bookings/{bookingId}/confirm-transfer", admin);

    private Task SetBankAsync(int workerId) => _factory.WithDbAsync(async db =>
    {
        (await db.WorkerProfiles.SingleAsync(w => w.UserId == workerId)).BankInfo = "ACB 123 - NHAN VIEN TEST";
        await db.SaveChangesAsync();
    });

    /// <summary>Nhan vien co san 190.000 d trong vi (mot don chuyen khoan da xac nhan).</summary>
    private async Task<(string Token, int Id, string Admin)> WorkerWithMoneyAsync(int districtId)
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var (customer, _) = await _flow.UserAsync("Customer");
        var (worker, id) = await _flow.ApprovedWorkerAsync(districtId);
        var booking = await _flow.CompletedBookingAsync(customer, worker, await _flow.ServiceAsync(), districtId, 2, "BankTransfer");
        Assert.Equal(HttpStatusCode.OK, (await ConfirmAsync(admin, booking)).StatusCode);
        return (worker, id, admin);
    }

    [Theory]
    [InlineData(200_000, 10_000)]
    [InlineData(1_000, 50)]
    [InlineData(1_010, 51)] // 50,5 -> 51
    [InlineData(1_009, 50)] // 50,45 -> 50
    public void Commission_IsFivePercent_RoundedToDong(decimal total, decimal expected) =>
        Assert.Equal(expected, WalletRules.Commission(total, 0.05m));

    [Fact]
    public async Task Cash_CompletingJob_DeductsCommission_Once()
    {
        var (customer, _) = await _flow.UserAsync("Customer");
        var (worker, _) = await _flow.ApprovedWorkerAsync(1);
        var service = await _flow.ServiceAsync();
        var id = await _flow.BookingAsync(customer, service, 1, BookingFlow.Start(9));
        await _flow.AcceptAsync(worker, id);
        Assert.Equal(0, await BalanceAsync(worker)); // moi nhan viec: chua tru

        await _flow.MoveStartAsync(id, DateTime.UtcNow.AddMinutes(10));
        Assert.Equal(HttpStatusCode.OK, (await _flow.ActAsync(worker, id, "start")).StatusCode);
        var done = await (await _flow.ActAsync(worker, id, "complete")).ReadJsonAsync();
        Assert.Equal(10_000, done.GetProperty("commissionAmount").GetDecimal());
        Assert.Equal(-10_000, await BalanceAsync(worker));

        // Bam lai / bao da thu tien khong tru them
        Assert.Equal(HttpStatusCode.Conflict, (await _flow.ActAsync(worker, id, "complete")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _flow.ActAsync(worker, id, "paid")).StatusCode);
        Assert.Equal(-10_000, await BalanceAsync(worker));

        var item = (await GetAsync($"{Mine}/transactions", worker)).GetProperty("items")[0];
        Assert.Equal("CashCommission", item.GetProperty("type").GetString());
        Assert.Equal(id, item.GetProperty("bookingId").GetInt32());
    }

    [Fact]
    public async Task Transfer_OnlyAdminConfirms_ThenWalletGets95Percent_Once()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var (customer, _) = await _flow.UserAsync("Customer");
        var (worker, _) = await _flow.ApprovedWorkerAsync(1);
        var id = await _flow.CompletedBookingAsync(customer, worker, await _flow.ServiceAsync(), 1, 2, "BankTransfer");

        Assert.Equal(0, await BalanceAsync(worker));
        var job = await GetAsync($"{BookingFlow.MyJobsUrl}/{id}", worker);
        Assert.False(job.GetProperty("canMarkPaid").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await _flow.ActAsync(worker, id, "paid")).StatusCode);

        var waiting = await GetAsync("/api/v1/admin/bookings?awaitingTransfer=true&pageSize=50", admin);
        Assert.Contains(waiting.GetProperty("items").EnumerateArray(), b => b.GetProperty("id").GetInt32() == id);

        var both = await Task.WhenAll(ConfirmAsync(admin, id), ConfirmAsync(admin, id)); // bam hai lan cung luc
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], both.Select(r => r.StatusCode).Order());
        Assert.Equal(190_000, await BalanceAsync(worker));

        var paid = await GetAsync($"/api/v1/bookings/{id}", customer);
        Assert.Equal("Paid", paid.GetProperty("paymentStatus").GetString());
        Assert.Equal(JsonValueKind.Null, paid.GetProperty("transferBankInfo").ValueKind);
    }

    [Fact]
    public async Task ConfirmTransfer_CashOrUnfinished_Returns409()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var (customer, _) = await _flow.UserAsync("Customer");
        var (worker, _) = await _flow.ApprovedWorkerAsync(1);
        var service = await _flow.ServiceAsync();
        var cash = await _flow.CompletedBookingAsync(customer, worker, service, 1, 2);
        var pending = await _flow.BookingAsync(customer, service, 1, BookingFlow.Start(15, 3), "BankTransfer");

        Assert.Equal(HttpStatusCode.Conflict, (await ConfirmAsync(admin, cash)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await ConfirmAsync(admin, pending)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ConfirmAsync(admin, 999999)).StatusCode);
    }

    [Fact]
    public async Task Withdraw_ChangesBalance_OnlyWhenApproved()
    {
        var (worker, workerId, admin) = await WorkerWithMoneyAsync(1);

        Assert.Equal("WALLET_BANK_INFO_REQUIRED", await (await RequestAsync(worker, "Withdrawal", 100_000)).ReadCodeAsync());
        await SetBankAsync(workerId);
        Assert.Equal("WALLET_INSUFFICIENT_BALANCE", await (await RequestAsync(worker, "Withdrawal", 190_001)).ReadCodeAsync());

        var created = await RequestAsync(worker, "Withdrawal", 100_000);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.ReadJsonAsync()).GetProperty("id").GetInt32();
        Assert.Equal("WALLET_REQUEST_PENDING", await (await RequestAsync(worker, "Withdrawal", 50_000)).ReadCodeAsync());
        Assert.Equal(190_000, await BalanceAsync(worker));

        var approve = $"{Admin}/requests/{id}/approve";
        var both = await Task.WhenAll(_client.SendAsync(HttpMethod.Patch, approve, admin), _client.SendAsync(HttpMethod.Patch, approve, admin));
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], both.Select(r => r.StatusCode).Order());
        Assert.Equal(90_000, await BalanceAsync(worker));

        // Vi khong con du luc duyet -> khong cho duyet
        var second = (await (await RequestAsync(worker, "Withdrawal", 90_000)).ReadJsonAsync()).GetProperty("id").GetInt32();
        var (customer, _) = await _flow.UserAsync("Customer");
        await _flow.CompletedBookingAsync(customer, worker, await _flow.ServiceAsync(), 1, 3); // tien mat: -10.000
        var late = await _client.SendAsync(HttpMethod.Patch, $"{Admin}/requests/{second}/approve", admin);
        Assert.Equal("WALLET_INSUFFICIENT_BALANCE", await late.ReadCodeAsync());
        Assert.Equal(80_000, await BalanceAsync(worker));
    }

    [Fact]
    public async Task Deposit_Reject_NeedsReason_And_KeepsBalance_ThenApproveAdds()
    {
        var admin = await AdminTokenAsync(_factory, _client);
        var (worker, _) = await _flow.ApprovedWorkerAsync(1);
        var first = (await (await RequestAsync(worker, "Deposit", 50_000)).ReadJsonAsync()).GetProperty("id").GetInt32();

        var noReason = await _client.SendAsync(HttpMethod.Patch, $"{Admin}/requests/{first}/reject", admin, new { reason = "" });
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        var rejected = await _client.SendAsync(HttpMethod.Patch, $"{Admin}/requests/{first}/reject", admin, new { reason = "Chưa nhận được tiền" });
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        Assert.Equal(0, await BalanceAsync(worker));
        Assert.Equal("Chưa nhận được tiền",
            (await GetAsync($"{Mine}/requests", worker)).GetProperty("items")[0].GetProperty("adminNote").GetString());
        Assert.Equal("WALLET_REQUEST_PROCESSED",
            await (await _client.SendAsync(HttpMethod.Patch, $"{Admin}/requests/{first}/approve", admin)).ReadCodeAsync());

        var second = (await (await RequestAsync(worker, "Deposit", 70_000)).ReadJsonAsync()).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(HttpMethod.Patch, $"{Admin}/requests/{second}/approve", admin)).StatusCode);
        Assert.Equal(70_000, await BalanceAsync(worker));
    }

    [Theory]
    [InlineData(49_999)]
    [InlineData(100_000_001)]
    [InlineData(50_000.5)]
    [InlineData(-100_000)]
    public async Task Request_InvalidAmount_Returns400(decimal amount)
    {
        var (worker, _) = await _flow.ApprovedWorkerAsync(1);
        var res = await RequestAsync(worker, "Deposit", amount);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.True((await res.ReadJsonAsync()).GetProperty("errors").TryGetProperty("Amount", out _));
    }

    [Fact]
    public async Task AdminSummary_And_WorkerWallets_MatchLedger()
    {
        var (worker, workerId, admin) = await WorkerWithMoneyAsync(1);
        var sum = await GetAsync(Admin, admin);
        var expected = await _factory.WithDbAsync(db => db.WalletTransactions.SumAsync(t => t.CommissionAmount));
        Assert.Equal(expected, sum.GetProperty("totalCommission").GetDecimal());
        Assert.Equal(expected, sum.GetProperty("monthCommission").GetDecimal());

        // So cai rieng cua nhan vien nay; nhan vien khac khong thay
        var ledger = await GetAsync($"{Admin}/transactions?workerId={workerId}", admin);
        Assert.Equal(1, ledger.GetProperty("total").GetInt32());
        Assert.Equal(190_000, await BalanceAsync(worker));
        var (other, _) = await _flow.ApprovedWorkerAsync(1);
        Assert.Equal(0, (await GetAsync($"{Mine}/transactions", other)).GetProperty("total").GetInt32());

        var wallets = await GetAsync($"{Admin}/workers?pageSize=50", admin);
        Assert.True(wallets.GetProperty("total").GetInt32() >= 2); // ca nhan vien chua co giao dich (so du 0)
    }
}
