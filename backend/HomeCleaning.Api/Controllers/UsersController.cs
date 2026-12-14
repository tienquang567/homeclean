using HomeCleaning.Api.Auth;
using HomeCleaning.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeCleaning.Api.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly AccountService _accounts;

    public UsersController(AccountService accounts) => _accounts = accounts;

    /// <summary>Sua ho so ca nhan (AU-05). Chi sua duoc chinh minh: id lay tu token, khong nhan tu client.</summary>
    [HttpPut("me")]
    public async Task<ActionResult<UserDto>> UpdateMe(UpdateProfileRequest request, CancellationToken ct)
        => await _accounts.UpdateProfileAsync(User.GetUserId(), request, ct);
}
