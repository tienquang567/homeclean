using HomeCleaning.Api.Auth;
using HomeCleaning.Application.Common;
using HomeCleaning.Application.Wallet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeCleaning.Api.Controllers;

/// <summary>Hoa hong va vi nhan vien, phia Admin (D56).</summary>
[ApiController]
[Route("api/v1/admin/wallet")]
[Authorize(Roles = AuthRoles.Admin)]
public class AdminWalletController : ControllerBase
{
    private readonly AdminWalletService _wallet;

    public AdminWalletController(AdminWalletService wallet) => _wallet = wallet;

    [HttpGet]
    public Task<AdminWalletSummaryDto> Summary(CancellationToken ct) => _wallet.GetSummaryAsync(ct);

    [HttpGet("workers")]
    public Task<PagedResult<AdminWorkerWalletDto>> Workers([FromQuery] PageQuery query, CancellationToken ct) =>
        _wallet.ListWorkersAsync(query, ct);

    [HttpGet("transactions")]
    public Task<PagedResult<AdminWalletTransactionDto>> Transactions([FromQuery] AdminWalletTransactionQuery query, CancellationToken ct) =>
        _wallet.ListTransactionsAsync(query, ct);

    [HttpGet("requests")]
    public Task<PagedResult<AdminWalletRequestDto>> Requests([FromQuery] AdminWalletRequestQuery query, CancellationToken ct) =>
        _wallet.ListRequestsAsync(query, ct);

    /// <summary>Da chuyen / da nhan tien that ben ngoai -> cong hoac tru vi.</summary>
    [HttpPatch("requests/{id:int}/approve")]
    public Task<AdminWalletRequestDto> Approve(int id, CancellationToken ct) => _wallet.ApproveAsync(User.GetUserId(), id, ct);

    [HttpPatch("requests/{id:int}/reject")]
    public Task<AdminWalletRequestDto> Reject(int id, RejectWalletRequest request, CancellationToken ct) =>
        _wallet.RejectAsync(User.GetUserId(), id, request.Reason, ct);
}
