using HomeCleaning.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Api.Controllers;

[ApiController]
[Route("api/v1/health")]
public class HealthController : ControllerBase
{
    private readonly IAppDbContext _db;

    public HealthController(IAppDbContext db) => _db = db;

    /// <summary>Kiem tra backend dang chay.</summary>
    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        status = "ok",
        service = "HomeCleaning.Api",
        timeUtc = DateTime.UtcNow
    });

    /// <summary>Kiem tra ket noi co so du lieu va so luong du lieu seed.</summary>
    [HttpGet("db")]
    public async Task<IActionResult> Db(CancellationToken ct)
    {
        if (!await _db.Database.CanConnectAsync(ct))
            return StatusCode(503, new { status = "database-unreachable" });

        return Ok(new
        {
            status = "ok",
            categories = await _db.Categories.CountAsync(ct),
            districts = await _db.Districts.CountAsync(ct),
            users = await _db.Users.CountAsync(ct)
        });
    }
}

