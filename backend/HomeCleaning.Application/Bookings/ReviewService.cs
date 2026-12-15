using HomeCleaning.Application.Common;
using HomeCleaning.Application.Interfaces;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Bookings;

/// <summary>
/// Danh gia nhan vien (RV-01..03; D48, D49). Moi lan tao / an / hien danh gia deu tinh lai
/// WorkerProfiles.AvgRating + ReviewCount tu cac danh gia dang hien, trong cung mot transaction (D18).
/// </summary>
public class ReviewService
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _time;
    private readonly BookingOptions _options;

    public ReviewService(IAppDbContext db, TimeProvider time, BookingOptions options)
    {
        _db = db;
        _time = time;
        _options = options;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    // ================= Khach danh gia (RV-01, D48) =================

    public async Task<ReviewDto> CreateAsync(int customerId, int bookingId, CreateReviewRequest req, CancellationToken ct)
    {
        // Don cua nguoi khac -> 404 (RV-4)
        var booking = await _db.Bookings.AsNoTracking()
            .Where(b => b.Id == bookingId && b.CustomerId == customerId)
            .Select(b => new { b.Status, b.WorkerId, b.CompletedAt })
            .FirstOrDefaultAsync(ct)
            ?? throw AppException.NotFound("Không tìm thấy đơn.");

        if (booking.Status != BookingStatus.Completed || booking.WorkerId is not { } workerId || booking.CompletedAt is not { } completedAt)
            throw NotAllowed("Chỉ đánh giá được đơn đã hoàn thành.");

        var now = Now;
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await LockWorkerAsync(workerId, now, ct);

        // Kiem tra trung SAU khi khoa: hai request cung luc thi request sau thay danh gia cua request truoc
        if (await _db.Reviews.AnyAsync(r => r.BookingId == bookingId, ct))
            throw AppException.Conflict("REVIEW_DUPLICATE", "Bạn đã đánh giá đơn này rồi.");
        if (now > BookingRules.ReviewDeadline(completedAt, _options))
            throw NotAllowed($"Đã quá {_options.ReviewWindowDays} ngày kể từ khi hoàn thành nên không thể đánh giá.");

        var review = new Review
        {
            BookingId = bookingId,
            Rating = req.Rating!.Value,
            Comment = string.IsNullOrWhiteSpace(req.Comment) ? null : req.Comment.Trim(),
            IsVisible = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        _db.Reviews.Add(review);
        await _db.SaveChangesAsync(ct);
        await RecomputeWorkerRatingAsync(workerId, now, ct);
        await tx.CommitAsync(ct);

        return ToDto(review);
    }

    /// <summary>Danh gia cua mot don (khach xem ca khi bi an).</summary>
    public Task<ReviewDto?> GetForBookingAsync(int bookingId, CancellationToken ct) =>
        _db.Reviews.AsNoTracking().Where(r => r.BookingId == bookingId)
            .Select(r => new ReviewDto
            {
                Id = r.Id, Rating = r.Rating, Comment = r.Comment, IsVisible = r.IsVisible, CreatedAt = r.CreatedAt
            })
            .FirstOrDefaultAsync(ct);

    // ================= Nhan vien xem (RV-02, D49) =================

    public Task<PagedResult<WorkerReviewItem>> ListForWorkerAsync(int workerId, PageQuery query, CancellationToken ct) =>
        _db.Reviews.AsNoTracking()
            .Where(r => r.IsVisible && r.Booking.WorkerId == workerId)
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Select(r => new WorkerReviewItem
            {
                Id = r.Id,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt,
                BookingId = r.BookingId,
                BookingCode = r.Booking.BookingCode,
                ServiceName = r.Booking.ServiceName
            })
            .ToPagedAsync(query, ct);

    // ================= Admin (RV-03, D49) =================

    public Task<PagedResult<AdminReviewItem>> ListForAdminAsync(AdminReviewQuery query, CancellationToken ct)
    {
        var q = _db.Reviews.AsNoTracking();
        if (query.IsVisible is { } visible)
            q = q.Where(r => r.IsVisible == visible);
        if (query.Rating is { } rating)
            q = q.Where(r => r.Rating == rating);

        return ProjectAdmin(q.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)).ToPagedAsync(query, ct);
    }

    public async Task<AdminReviewItem> SetVisibilityAsync(int reviewId, bool isVisible, CancellationToken ct)
    {
        var review = await _db.Reviews.Include(r => r.Booking)
            .FirstOrDefaultAsync(r => r.Id == reviewId, ct)
            ?? throw AppException.NotFound("Không tìm thấy đánh giá.");

        // Gui lai cung gia tri -> khong doi gi (D49)
        if (review.IsVisible != isVisible)
        {
            var now = Now;
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            if (review.Booking.WorkerId is { } workerId)
                await LockWorkerAsync(workerId, now, ct);

            review.IsVisible = isVisible;
            review.UpdatedAt = now;
            await _db.SaveChangesAsync(ct);
            if (review.Booking.WorkerId is { } id)
                await RecomputeWorkerRatingAsync(id, now, ct);
            await tx.CommitAsync(ct);
        }

        return await ProjectAdmin(_db.Reviews.AsNoTracking().Where(r => r.Id == reviewId)).FirstAsync(ct);
    }

    // ================= Ho tro =================

    /// <summary>
    /// Khoa dong ho so nhan vien den het transaction: cac danh gia cung luc cua cung mot nhan vien
    /// xep hang lan luot, nen diem trung binh tinh lai luon thay du cac danh gia da luu.
    /// </summary>
    private async Task LockWorkerAsync(int workerId, DateTime now, CancellationToken ct)
    {
        var profile = await _db.WorkerProfiles.FirstAsync(w => w.UserId == workerId, ct);
        profile.UpdatedAt = now; // ghi ngay -> SQL Server giu khoa dong nay toi khi transaction ket thuc
        await _db.SaveChangesAsync(ct);
    }

    private async Task RecomputeWorkerRatingAsync(int workerId, DateTime now, CancellationToken ct)
    {
        var visible = _db.Reviews.Where(r => r.IsVisible && r.Booking.WorkerId == workerId);
        var count = await visible.CountAsync(ct);
        var sum = count == 0 ? 0 : await visible.SumAsync(r => r.Rating, ct);

        var profile = await _db.WorkerProfiles.FirstAsync(w => w.UserId == workerId, ct);
        profile.ReviewCount = count;
        profile.AvgRating = count == 0 ? 0 : Math.Round((decimal)sum / count, 2, MidpointRounding.AwayFromZero);
        profile.UpdatedAt = now;
        await _db.SaveChangesAsync(ct);
    }

    private static IQueryable<AdminReviewItem> ProjectAdmin(IQueryable<Review> q) =>
        q.Select(r => new AdminReviewItem
        {
            Id = r.Id,
            Rating = r.Rating,
            Comment = r.Comment,
            IsVisible = r.IsVisible,
            CreatedAt = r.CreatedAt,
            BookingId = r.BookingId,
            BookingCode = r.Booking.BookingCode,
            ServiceName = r.Booking.ServiceName,
            CustomerName = r.Booking.Customer.FullName,
            WorkerId = r.Booking.WorkerId,
            WorkerName = r.Booking.Worker != null ? r.Booking.Worker.User.FullName : null
        });

    private static ReviewDto ToDto(Review r) => new()
    {
        Id = r.Id, Rating = r.Rating, Comment = r.Comment, IsVisible = r.IsVisible, CreatedAt = r.CreatedAt
    };

    private static AppException NotAllowed(string message) => AppException.Conflict("REVIEW_NOT_ALLOWED", message);
}
