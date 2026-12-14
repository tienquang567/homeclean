using HomeCleaning.Api.Auth;
using HomeCleaning.Application.Workers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeCleaning.Api.Controllers;

/// <summary>Nhan vien quan ly ho so cua chinh minh (WK-01). Id lay tu token.</summary>
[ApiController]
[Route("api/v1/workers/me")]
[Authorize(Roles = AuthRoles.Worker)]
public class WorkersController : ControllerBase
{
    private readonly WorkerProfileService _profiles;

    public WorkersController(WorkerProfileService profiles) => _profiles = profiles;

    [HttpGet("profile")]
    public Task<WorkerProfileDto> GetProfile(CancellationToken ct) =>
        _profiles.GetMyProfileAsync(User.GetUserId(), ct);

    /// <summary>Cap nhat gioi thieu, kinh nghiem, thong tin nhan tien va khu vuc. Dang bi tu choi -> tu gui lai cho duyet (D35).</summary>
    [HttpPut("profile")]
    public Task<WorkerProfileDto> UpdateProfile(UpdateWorkerProfileRequest request, CancellationToken ct) =>
        _profiles.UpdateMyProfileAsync(User.GetUserId(), request, ct);
}
