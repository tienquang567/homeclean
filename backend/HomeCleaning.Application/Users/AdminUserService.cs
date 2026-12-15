using HomeCleaning.Application.Common;
using HomeCleaning.Application.Interfaces;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Users;

/// <summary>
/// Admin xem va khoa/mo tai khoan (AD-01, D50). Khong khoa duoc tai khoan Admin.
/// Xoa cache IsActive (de khoa co hieu luc ngay) la viec cua tang Api sau khi goi Lock/Unlock.
/// </summary>
public class AdminUserService
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _time;

    public AdminUserService(IAppDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public Task<PagedResult<AdminUserListItem>> ListAsync(AdminUserQuery query, CancellationToken ct)
    {
        var q = _db.Users.AsNoTracking().AsQueryable();
        if (query.Role is { } role)
            q = q.Where(u => u.Role == role);
        if (query.IsActive is { } active)
            q = q.Where(u => u.IsActive == active);
        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.Trim();
            q = q.Where(u => u.FullName.Contains(term) || u.Email.Contains(term) || u.Phone.Contains(term));
        }

        return q.OrderByDescending(u => u.CreatedAt).ThenByDescending(u => u.Id)
            .Select(u => new AdminUserListItem
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                Phone = u.Phone,
                Role = u.Role,
                IsActive = u.IsActive,
                ApprovalStatus = u.WorkerProfile != null ? u.WorkerProfile.ApprovalStatus : (WorkerApprovalStatus?)null,
                CreatedAt = u.CreatedAt
            })
            .ToPagedAsync(query, ct);
    }

    public async Task<AdminUserDetailDto> GetAsync(int userId, CancellationToken ct)
    {
        var dto = await _db.Users.AsNoTracking().Where(u => u.Id == userId)
            .Select(u => new AdminUserDetailDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                Phone = u.Phone,
                Role = u.Role,
                IsActive = u.IsActive,
                ApprovalStatus = u.WorkerProfile != null ? u.WorkerProfile.ApprovalStatus : (WorkerApprovalStatus?)null,
                CreatedAt = u.CreatedAt,
                Address = u.Address,
                UpdatedAt = u.UpdatedAt
            })
            .FirstOrDefaultAsync(ct)
            ?? throw NotFound();

        dto.BookingCount = await _db.Bookings.CountAsync(b => b.CustomerId == userId, ct);
        dto.ActiveBookingCount = await _db.Bookings.CountAsync(b => b.CustomerId == userId
            && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress), ct);

        if (dto.Role == UserRole.Worker)
        {
            dto.Worker = await _db.WorkerProfiles.AsNoTracking().Where(w => w.UserId == userId)
                .Select(w => new AdminUserWorkerStats
                {
                    ApprovalStatus = w.ApprovalStatus,
                    CompletedCount = w.CompletedCount,
                    CancelledByWorkerCount = w.CancelledByWorkerCount,
                    AvgRating = w.AvgRating,
                    ReviewCount = w.ReviewCount
                })
                .FirstOrDefaultAsync(ct);
            if (dto.Worker is not null)
                dto.Worker.ActiveJobCount = await _db.Bookings.CountAsync(b => b.WorkerId == userId
                    && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress), ct);
        }
        return dto;
    }

    public Task<AdminUserDetailDto> LockAsync(int userId, CancellationToken ct) => SetActiveAsync(userId, false, ct);

    public Task<AdminUserDetailDto> UnlockAsync(int userId, CancellationToken ct) => SetActiveAsync(userId, true, ct);

    private async Task<AdminUserDetailDto> SetActiveAsync(int userId, bool active, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct) ?? throw NotFound();
        if (!active && user.Role == UserRole.Admin)
            throw AppException.BadRequest("USER_LOCK_NOT_ALLOWED", "Không thể khoá tài khoản quản trị viên.");

        // Da o dung trang thai -> khong doi gi (D50)
        if (user.IsActive != active)
        {
            user.IsActive = active;
            user.UpdatedAt = _time.GetUtcNow().UtcDateTime;
            await _db.SaveChangesAsync(ct);
        }
        return await GetAsync(userId, ct);
    }

    private static AppException NotFound() => AppException.NotFound("Không tìm thấy người dùng.");
}
