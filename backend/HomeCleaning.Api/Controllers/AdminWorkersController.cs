using HomeCleaning.Api.Auth;
using HomeCleaning.Application.Common;
using HomeCleaning.Application.Workers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeCleaning.Api.Controllers;

/// <summary>Admin xem va duyet nhan vien (WK-02, D35).</summary>
[ApiController]
[Route("api/v1/admin/workers")]
[Authorize(Roles = AuthRoles.Admin)]
public class AdminWorkersController : ControllerBase
{
    private readonly AdminWorkerService _workers;

    public AdminWorkersController(AdminWorkerService workers) => _workers = workers;

    /// <summary>Danh sach co phan trang. Loc theo status, tim theo ten/email/so dien thoai (q).</summary>
    [HttpGet]
    public Task<PagedResult<AdminWorkerListItem>> List([FromQuery] AdminWorkerQuery query, CancellationToken ct) =>
        _workers.ListAsync(query, ct);

    [HttpGet("{id:int}")]
    public Task<WorkerProfileDto> Get(int id, CancellationToken ct) => _workers.GetAsync(id, ct);

    [HttpPatch("{id:int}/approve")]
    public Task<WorkerProfileDto> Approve(int id, CancellationToken ct) => _workers.ApproveAsync(id, ct);

    [HttpPatch("{id:int}/reject")]
    public Task<WorkerProfileDto> Reject(int id, ReasonRequest request, CancellationToken ct) =>
        _workers.RejectAsync(id, request.Reason, ct);

    [HttpPatch("{id:int}/suspend")]
    public Task<WorkerProfileDto> Suspend(int id, ReasonRequest request, CancellationToken ct) =>
        _workers.SuspendAsync(id, request.Reason, ct);

    [HttpPatch("{id:int}/reactivate")]
    public Task<WorkerProfileDto> Reactivate(int id, CancellationToken ct) => _workers.ReactivateAsync(id, ct);
}
