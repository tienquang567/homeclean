using HomeCleaning.Api.Auth;
using HomeCleaning.Application.Common;
using HomeCleaning.Application.Wallet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeCleaning.Api.Controllers;

/// <summary>Vi cua chinh nhan vien dang dang nhap (D56).</summary>
[ApiController]
[Route("api/v1/workers/me/wallet")]
[Authorize(Roles = AuthRoles.Worker)]
public class WorkerWalletController : ControllerBase
{
    private readonly WalletService _wallet;

    public WorkerWalletController(WalletService wallet) => _wallet = wallet;

    [HttpGet]
    public Task<WalletSummaryDto> Summary(CancellationToken ct) => _wallet.GetSummaryAsync(User.GetUserId(), ct);

    [HttpGet("transactions")]
    public Task<PagedResult<WalletTransactionDto>> Transactions([FromQuery] PageQuery query, CancellationToken ct) =>
        _wallet.ListTransactionsAsync(User.GetUserId(), query, ct);

    [HttpGet("requests")]
    public Task<PagedResult<WalletRequestDto>> Requests([FromQuery] PageQuery query, CancellationToken ct) =>
        _wallet.ListRequestsAsync(User.GetUserId(), query, ct);

    /// <summary>Gui yeu cau nap/rut; so du chi doi khi Admin duyet.</summary>
    [HttpPost("requests")]
    public async Task<IActionResult> Create(CreateWalletRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await _wallet.CreateRequestAsync(User.GetUserId(), request, ct));
}
