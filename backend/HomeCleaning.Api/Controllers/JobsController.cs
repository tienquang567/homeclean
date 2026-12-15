using HomeCleaning.Api.Auth;
using HomeCleaning.Application.Bookings;
using HomeCleaning.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeCleaning.Api.Controllers;

/// <summary>Viec moi cho nhan vien va nhan viec (WK-03, WK-04; D43, D44). Chi nhan vien Approved.</summary>
[ApiController]
[Route("api/v1/jobs")]
[Authorize(Roles = AuthRoles.Worker)]
public class JobsController : ControllerBase
{
    private readonly WorkerJobService _jobs;

    public JobsController(WorkerJobService jobs) => _jobs = jobs;

    /// <summary>Don dang cho nhan trong khu vuc cua minh, khong trung lich. Khong co dia chi / SDT khach.</summary>
    [HttpGet]
    public Task<PagedResult<JobListItem>> List([FromQuery] JobBoardQuery query, CancellationToken ct) =>
        _jobs.ListJobsAsync(User.GetUserId(), query, ct);

    /// <summary>Nhan viec, ai truoc duoc truoc. Nguoi cham hon -> 409 BOOKING_ALREADY_TAKEN.</summary>
    [HttpPost("{id:int}/accept")]
    public Task<WorkerBookingDetailDto> Accept(int id, CancellationToken ct) =>
        _jobs.AcceptAsync(User.GetUserId(), id, ct);
}
