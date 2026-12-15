using HomeCleaning.Api.Auth;
using HomeCleaning.Application.Bookings;
using HomeCleaning.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeCleaning.Api.Controllers;

/// <summary>Admin xem moi don va huy cuong che (BK-09, D51).</summary>
[ApiController]
[Route("api/v1/admin/bookings")]
[Authorize(Roles = AuthRoles.Admin)]
public class AdminBookingsController : ControllerBase
{
    private readonly AdminBookingService _bookings;
    private readonly NearbyWorkerService _nearby;

    public AdminBookingsController(AdminBookingService bookings, NearbyWorkerService nearby)
    {
        _bookings = bookings;
        _nearby = nearby;
    }

    /// <summary>Loc status, districtId, customerId, workerId; tim q (ma don / ten khach / lien he). Moi dat truoc.</summary>
    [HttpGet]
    public Task<PagedResult<AdminBookingListItem>> List([FromQuery] AdminBookingQuery query, CancellationToken ct) =>
        _bookings.ListAsync(query, ct);

    [HttpGet("{id:int}")]
    public Task<AdminBookingDetailDto> Get(int id, CancellationToken ct) => _bookings.GetAsync(id, ct);

    /// <summary>Toi da 5 nhan vien gan nhat dang nhan duoc don nay (D57). Don khong con Pending -> danh sach rong.</summary>
    [HttpGet("{id:int}/nearest-workers")]
    public Task<List<NearestWorkerDto>> NearestWorkers(int id, CancellationToken ct) => _nearby.NearestForBookingAsync(id, ct);

    /// <summary>Huy don Pending/Confirmed, ly do bat buoc.</summary>
    [HttpPatch("{id:int}/cancel")]
    public Task<AdminBookingDetailDto> Cancel(int id, AdminCancelBookingRequest request, CancellationToken ct) =>
        _bookings.CancelAsync(User.GetUserId(), id, request.Reason, ct);

    /// <summary>Da nhan tien khach chuyen khoan -> don da thanh toan, cong vi nhan vien (D56).</summary>
    [HttpPatch("{id:int}/confirm-transfer")]
    public Task<AdminBookingDetailDto> ConfirmTransfer(int id, CancellationToken ct) => _bookings.ConfirmTransferAsync(id, ct);
}
