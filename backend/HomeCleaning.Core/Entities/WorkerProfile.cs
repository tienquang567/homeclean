using HomeCleaning.Core.Enums;

namespace HomeCleaning.Core.Entities;

/// <summary>
/// Ho so nhan vien (D29). Khoa chinh = UserId (1-1 voi User) de DB dam bao
/// Bookings.WorkerId / WorkerAreas.WorkerId luon tro toi mot nhan vien.
/// </summary>
public class WorkerProfile
{
    public int UserId { get; set; }

    public string Introduction { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }

    /// <summary>Tai khoan nhan tien rut tu vi (D56); chi nhan vien va Admin thay.</summary>
    public string? BankInfo { get; set; }

    /// <summary>Noi xuat phat nhan vien tu ghim (D57), co the trong; chi nhan vien va Admin thay.</summary>
    public double? BaseLatitude { get; set; }
    public double? BaseLongitude { get; set; }

    public WorkerApprovalStatus ApprovalStatus { get; set; } = WorkerApprovalStatus.Pending;
    public string? AdminNote { get; set; }
    public DateTime? ApprovedAt { get; set; }

    public int CompletedCount { get; set; }
    public int CancelledByWorkerCount { get; set; }

    /// <summary>D18 (v3): cap nhat cung transaction khi tao/an/hien danh gia.</summary>
    public decimal AvgRating { get; set; }
    public int ReviewCount { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User User { get; set; } = null!;
    public ICollection<WorkerArea> Areas { get; set; } = new List<WorkerArea>();
}
