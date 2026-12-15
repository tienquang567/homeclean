using HomeCleaning.Api.Auth;
using HomeCleaning.Application.Bookings;
using HomeCleaning.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeCleaning.Api.Controllers;

/// <summary>Admin xem va an/hien danh gia (RV-03, D49). An/hien tinh lai diem nhan vien.</summary>
[ApiController]
[Route("api/v1/admin/reviews")]
[Authorize(Roles = AuthRoles.Admin)]
public class AdminReviewsController : ControllerBase
{
    private readonly ReviewService _reviews;

    public AdminReviewsController(ReviewService reviews) => _reviews = reviews;

    /// <summary>Moi nhat truoc. Loc isVisible, rating.</summary>
    [HttpGet]
    public Task<PagedResult<AdminReviewItem>> List([FromQuery] AdminReviewQuery query, CancellationToken ct) =>
        _reviews.ListForAdminAsync(query, ct);

    [HttpPatch("{id:int}/visibility")]
    public Task<AdminReviewItem> SetVisibility(int id, ReviewVisibilityRequest request, CancellationToken ct) =>
        _reviews.SetVisibilityAsync(id, request.IsVisible!.Value, ct);
}
