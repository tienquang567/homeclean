using HomeCleaning.Api.Auth;
using HomeCleaning.Application.Bookings;
using HomeCleaning.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HomeCleaning.Api.Controllers;

/// <summary>Viec nhan vien da nhan (WK-05, D45). Chi viec cua chinh minh; cua nguoi khac -> 404.</summary>
[ApiController]
[Route("api/v1/workers/me/bookings")]
[Authorize(Roles = AuthRoles.Worker)]
public class WorkerBookingsController : ControllerBase
{
    private readonly WorkerJobService _jobs;
    private readonly ReviewService _reviews;

    public WorkerBookingsController(WorkerJobService jobs, ReviewService reviews)
    {
        _jobs = jobs;
        _reviews = reviews;
    }

    [HttpGet]
    public Task<PagedResult<WorkerBookingListItem>> List([FromQuery] WorkerBookingQuery query, CancellationToken ct) =>
        _jobs.ListMyBookingsAsync(User.GetUserId(), query, ct);

    [HttpGet("{id:int}")]
    public Task<WorkerBookingDetailDto> Get(int id, CancellationToken ct) =>
        _jobs.GetMyBookingAsync(User.GetUserId(), id, ct);

    /// <summary>Bat dau lam (som nhat 30 phut truoc gio hen).</summary>
    [HttpPatch("{id:int}/start")]
    public Task<WorkerBookingDetailDto> Start(int id, CancellationToken ct) =>
        _jobs.StartAsync(User.GetUserId(), id, ct);

    [HttpPatch("{id:int}/complete")]
    public Task<WorkerBookingDetailDto> Complete(int id, CancellationToken ct) =>
        _jobs.CompleteAsync(User.GetUserId(), id, ct);

    /// <summary>Danh dau da thu tien (sau khi hoan thanh).</summary>
    [HttpPatch("{id:int}/paid")]
    public Task<WorkerBookingDetailDto> MarkPaid(int id, CancellationToken ct) =>
        _jobs.MarkPaidAsync(User.GetUserId(), id, ct);

    /// <summary>Bo nhan (D46): con >= 4h truoc gio hen; don quay ve hang cho. Body co the bo trong.</summary>
    [HttpPatch("{id:int}/release")]
    public async Task<IActionResult> Release(int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ReleaseJobRequest? request, CancellationToken ct)
    {
        await _jobs.ReleaseAsync(User.GetUserId(), id, request?.Reason, ct);
        return NoContent();
    }

    /// <summary>Danh gia cua khach ve minh, chi danh gia dang hien (D49).</summary>
    [HttpGet("~/api/v1/workers/me/reviews")]
    public Task<PagedResult<WorkerReviewItem>> Reviews([FromQuery] PageQuery query, CancellationToken ct) =>
        _reviews.ListForWorkerAsync(User.GetUserId(), query, ct);
}
