using HomeCleaning.Api.Auth;
using HomeCleaning.Application.Common;
using HomeCleaning.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeCleaning.Api.Controllers;

/// <summary>Admin xem va khoa/mo tai khoan (AD-01, D50). Khoa co hieu luc ngay nho xoa cache IsActive.</summary>
[ApiController]
[Route("api/v1/admin/users")]
[Authorize(Roles = AuthRoles.Admin)]
public class AdminUsersController : ControllerBase
{
    private readonly AdminUserService _users;
    private readonly ActiveUserCache _activeCache;

    public AdminUsersController(AdminUserService users, ActiveUserCache activeCache)
    {
        _users = users;
        _activeCache = activeCache;
    }

    /// <summary>Loc role, isActive; tim theo ten/email/SDT (q). Moi nhat truoc.</summary>
    [HttpGet]
    public Task<PagedResult<AdminUserListItem>> List([FromQuery] AdminUserQuery query, CancellationToken ct) =>
        _users.ListAsync(query, ct);

    [HttpGet("{id:int}")]
    public Task<AdminUserDetailDto> Get(int id, CancellationToken ct) => _users.GetAsync(id, ct);

    [HttpPatch("{id:int}/lock")]
    public async Task<AdminUserDetailDto> Lock(int id, CancellationToken ct)
    {
        var user = await _users.LockAsync(id, ct);
        _activeCache.Invalidate(id); // token cu bi tu choi ngay o request ke tiep
        return user;
    }

    [HttpPatch("{id:int}/unlock")]
    public async Task<AdminUserDetailDto> Unlock(int id, CancellationToken ct)
    {
        var user = await _users.UnlockAsync(id, ct);
        _activeCache.Invalidate(id);
        return user;
    }
}
