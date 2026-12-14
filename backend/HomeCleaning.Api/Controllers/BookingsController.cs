using HomeCleaning.Api.Auth;
using HomeCleaning.Application.Bookings;
using HomeCleaning.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HomeCleaning.Api.Controllers;

/// <summary>Don dat lich cua khach (BK-01, BK-02, BK-03). Khach khong chon nhan vien (D28, D40). Id khach lay tu token.</summary>
[ApiController]
[Route("api/v1/bookings")]
[Authorize(Roles = AuthRoles.Customer)]
public class BookingsController : ControllerBase
{
    private readonly CustomerBookingService _bookings;

    public BookingsController(CustomerBookingService bookings) => _bookings = bookings;

    /// <summary>Tinh thu tong tien, gio ket thuc va kiem tra gio hop le. Khong luu gi.</summary>
    [HttpPost("quote")]
    public Task<QuoteResponse> Quote(QuoteBookingRequest request, CancellationToken ct) =>
        _bookings.QuoteAsync(User.GetUserId(), request, ct);

    /// <summary>Tao don o trang thai Pending, chua co nhan vien. workerId/gia trong body (neu co) bi bo qua.</summary>
    [HttpPost]
    public async Task<ActionResult<BookingDetailDto>> Create(CreateBookingRequest request, CancellationToken ct)
    {
        var booking = await _bookings.CreateAsync(User.GetUserId(), request, ct);
        return CreatedAtAction(nameof(Get), new { id = booking.Id }, booking);
    }

    [HttpGet]
    public Task<PagedResult<BookingListItem>> List([FromQuery] CustomerBookingQuery query, CancellationToken ct) =>
        _bookings.ListAsync(User.GetUserId(), query, ct);

    [HttpGet("{id:int}")]
    public Task<BookingDetailDto> Get(int id, CancellationToken ct) =>
        _bookings.GetAsync(User.GetUserId(), id, ct);

    [HttpGet("{id:int}/history")]
    public Task<List<BookingHistoryDto>> History(int id, CancellationToken ct) =>
        _bookings.GetHistoryAsync(User.GetUserId(), id, ct);

    /// <summary>Huy don (D42): Pending truoc gio hen; Confirmed con >= 4h. Body co the bo trong.</summary>
    [HttpPatch("{id:int}/cancel")]
    public Task<BookingDetailDto> Cancel(int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CancelBookingRequest? request, CancellationToken ct) =>
        _bookings.CancelAsync(User.GetUserId(), id, request?.Reason, ct);
}
