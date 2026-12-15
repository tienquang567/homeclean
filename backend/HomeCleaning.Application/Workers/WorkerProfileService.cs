using HomeCleaning.Application.Catalog;
using HomeCleaning.Application.Common;
using HomeCleaning.Application.Interfaces;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Workers;

/// <summary>Nhan vien xem/sua ho so va khu vuc lam viec cua chinh minh (WK-01).</summary>
public class WorkerProfileService
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _time;

    public WorkerProfileService(IAppDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<WorkerProfileDto> GetMyProfileAsync(int userId, CancellationToken ct) =>
        await WorkerQueries.GetDtoAsync(_db, userId, ct)
        ?? throw AppException.NotFound("Không tìm thấy hồ sơ nhân viên.");

    public async Task<WorkerProfileDto> UpdateMyProfileAsync(int userId, UpdateWorkerProfileRequest req, CancellationToken ct)
    {
        var profile = await _db.WorkerProfiles.Include(w => w.Areas)
            .FirstOrDefaultAsync(w => w.UserId == userId, ct)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ nhân viên.");

        // Khu vuc: bo trung lap, phai ton tai trong bang Districts (WP-1)
        var wanted = req.DistrictIds.Distinct().ToList();
        var existing = await _db.Districts.Where(d => wanted.Contains(d.Id)).CountAsync(ct);
        if (existing != wanted.Count)
            throw AppException.BadRequest("VALIDATION_FAILED", "Khu vực làm việc không hợp lệ.");

        profile.Introduction = req.Introduction.Trim();
        profile.ExperienceYears = req.ExperienceYears;
        profile.BankInfo = string.IsNullOrWhiteSpace(req.BankInfo) ? null : req.BankInfo.Trim();
        profile.BaseLatitude = req.BaseLatitude;
        profile.BaseLongitude = req.BaseLongitude;

        foreach (var area in profile.Areas.Where(a => !wanted.Contains(a.DistrictId)).ToList())
            profile.Areas.Remove(area);
        foreach (var districtId in wanted.Where(id => profile.Areas.All(a => a.DistrictId != id)))
            profile.Areas.Add(new WorkerArea { WorkerId = userId, DistrictId = districtId });

        // D35: bi tu choi -> sua ho so la tu gui lai cho Admin duyet (WP-4). Giu AdminNote de nhan vien con xem ly do cu.
        if (profile.ApprovalStatus == WorkerApprovalStatus.Rejected)
            profile.ApprovalStatus = WorkerApprovalStatus.Pending;

        profile.UpdatedAt = _time.GetUtcNow().UtcDateTime;
        await _db.SaveChangesAsync(ct);

        return (await WorkerQueries.GetDtoAsync(_db, userId, ct))!;
    }
}

/// <summary>Truy van dung chung cho nhan vien va Admin.</summary>
internal static class WorkerQueries
{
    public static Task<WorkerProfileDto?> GetDtoAsync(IAppDbContext db, int userId, CancellationToken ct) =>
        db.WorkerProfiles.AsNoTracking()
            .Where(w => w.UserId == userId)
            .Select(w => new WorkerProfileDto
            {
                UserId = w.UserId,
                FullName = w.User.FullName,
                Email = w.User.Email,
                Phone = w.User.Phone,
                IsActive = w.User.IsActive,
                Introduction = w.Introduction,
                ExperienceYears = w.ExperienceYears,
                BankInfo = w.BankInfo,
                BaseLatitude = w.BaseLatitude,
                BaseLongitude = w.BaseLongitude,
                ApprovalStatus = w.ApprovalStatus.ToString(),
                AdminNote = w.AdminNote,
                ApprovedAt = w.ApprovedAt,
                CompletedCount = w.CompletedCount,
                CancelledByWorkerCount = w.CancelledByWorkerCount,
                AvgRating = w.AvgRating,
                ReviewCount = w.ReviewCount,
                Districts = w.Areas.OrderBy(a => a.DistrictId)
                    .Select(a => new DistrictDto { Id = a.DistrictId, Name = a.District.Name }).ToList(),
                IsProfileComplete = w.Introduction != "" && w.Areas.Any(),
                CreatedAt = w.CreatedAt,
                UpdatedAt = w.UpdatedAt
            })
            .FirstOrDefaultAsync(ct);
}
