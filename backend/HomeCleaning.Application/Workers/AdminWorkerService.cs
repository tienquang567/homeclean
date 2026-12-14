using HomeCleaning.Application.Common;
using HomeCleaning.Application.Interfaces;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Workers;

/// <summary>
/// Admin xem va duyet nhan vien (WK-02). May trang thai (D35):
/// Pending -> Approved | Rejected; Rejected -> Pending (nhan vien tu gui lai); Approved -> Suspended; Suspended -> Approved.
/// </summary>
public class AdminWorkerService
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _time;

    public AdminWorkerService(IAppDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public Task<PagedResult<AdminWorkerListItem>> ListAsync(AdminWorkerQuery query, CancellationToken ct)
    {
        var q = _db.WorkerProfiles.AsNoTracking().AsQueryable();

        if (query.Status is { } status)
            q = q.Where(w => w.ApprovalStatus == status);

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.Trim();
            q = q.Where(w => w.User.FullName.Contains(term) || w.User.Email.Contains(term) || w.User.Phone.Contains(term));
        }

        // Hang cho duyet: ai dang ky truoc xu ly truoc; con lai: moi nhat len dau
        q = query.Status == WorkerApprovalStatus.Pending
            ? q.OrderBy(w => w.CreatedAt).ThenBy(w => w.UserId)
            : q.OrderByDescending(w => w.CreatedAt).ThenByDescending(w => w.UserId);

        return q.Select(w => new AdminWorkerListItem
        {
            UserId = w.UserId,
            FullName = w.User.FullName,
            Email = w.User.Email,
            Phone = w.User.Phone,
            IsActive = w.User.IsActive,
            ApprovalStatus = w.ApprovalStatus.ToString(),
            ExperienceYears = w.ExperienceYears,
            DistrictNames = w.Areas.OrderBy(a => a.DistrictId).Select(a => a.District.Name).ToList(),
            IsProfileComplete = w.Introduction != "" && w.Areas.Any(),
            CreatedAt = w.CreatedAt
        }).ToPagedAsync(query, ct);
    }

    public async Task<WorkerProfileDto> GetAsync(int userId, CancellationToken ct) =>
        await WorkerQueries.GetDtoAsync(_db, userId, ct) ?? throw NotFound();

    public async Task<WorkerProfileDto> ApproveAsync(int userId, CancellationToken ct)
    {
        var w = await LoadAsync(userId, ct);
        EnsureStatus(w, WorkerApprovalStatus.Pending, "duyệt");
        if (string.IsNullOrWhiteSpace(w.Introduction) || w.Areas.Count == 0)
            throw AppException.Conflict("WORKER_PROFILE_INCOMPLETE",
                "Hồ sơ nhân viên chưa hoàn thiện (cần phần giới thiệu và ít nhất một khu vực làm việc).");

        var now = _time.GetUtcNow().UtcDateTime;
        w.ApprovalStatus = WorkerApprovalStatus.Approved;
        w.ApprovedAt = now;
        w.AdminNote = null;
        return await SaveAsync(w, now, ct);
    }

    public async Task<WorkerProfileDto> RejectAsync(int userId, string reason, CancellationToken ct)
    {
        var w = await LoadAsync(userId, ct);
        EnsureStatus(w, WorkerApprovalStatus.Pending, "từ chối");
        w.ApprovalStatus = WorkerApprovalStatus.Rejected;
        w.AdminNote = reason.Trim();
        return await SaveAsync(w, _time.GetUtcNow().UtcDateTime, ct);
    }

    public async Task<WorkerProfileDto> SuspendAsync(int userId, string reason, CancellationToken ct)
    {
        var w = await LoadAsync(userId, ct);
        EnsureStatus(w, WorkerApprovalStatus.Approved, "tạm ngưng");
        w.ApprovalStatus = WorkerApprovalStatus.Suspended;
        w.AdminNote = reason.Trim();
        return await SaveAsync(w, _time.GetUtcNow().UtcDateTime, ct);
    }

    public async Task<WorkerProfileDto> ReactivateAsync(int userId, CancellationToken ct)
    {
        var w = await LoadAsync(userId, ct);
        EnsureStatus(w, WorkerApprovalStatus.Suspended, "mở lại");
        w.ApprovalStatus = WorkerApprovalStatus.Approved;
        w.AdminNote = null;
        return await SaveAsync(w, _time.GetUtcNow().UtcDateTime, ct);
    }

    private async Task<WorkerProfile> LoadAsync(int userId, CancellationToken ct) =>
        await _db.WorkerProfiles.Include(w => w.Areas).FirstOrDefaultAsync(w => w.UserId == userId, ct)
        ?? throw NotFound();

    private async Task<WorkerProfileDto> SaveAsync(WorkerProfile w, DateTime now, CancellationToken ct)
    {
        w.UpdatedAt = now;
        await _db.SaveChangesAsync(ct);
        return (await WorkerQueries.GetDtoAsync(_db, w.UserId, ct))!;
    }

    private static void EnsureStatus(WorkerProfile w, WorkerApprovalStatus required, string action)
    {
        if (w.ApprovalStatus != required)
            throw AppException.Conflict("WORKER_INVALID_TRANSITION",
                $"Không thể {action} nhân viên đang ở trạng thái {w.ApprovalStatus}.");
    }

    private static AppException NotFound() => AppException.NotFound("Không tìm thấy nhân viên.");
}
