using HomeCleaning.Api.Auth;
using HomeCleaning.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HomeCleaning.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly AccountService _accounts;

    public AuthController(AccountService accounts) => _accounts = accounts;

    /// <summary>Dang ky Khach hang (Customer) hoac Nhan vien (Worker) (AU-01, AU-02). Khong cap token; client goi login sau do.</summary>
    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var user = await _accounts.RegisterAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, user);
    }

    /// <summary>Dang nhap, nhan JWT (AU-03).</summary>
    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
        => await _accounts.LoginAsync(request, ct);

    /// <summary>Thong tin nguoi dung hien tai.</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> Me(CancellationToken ct)
        => await _accounts.GetMeAsync(User.GetUserId(), ct);

    /// <summary>Doi mat khau (AU-05).</summary>
    [HttpPost("change-password")]
    [Authorize]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
    {
        await _accounts.ChangePasswordAsync(User.GetUserId(), request, ct);
        return NoContent();
    }
}
