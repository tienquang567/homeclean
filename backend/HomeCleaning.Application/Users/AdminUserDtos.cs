using System.ComponentModel.DataAnnotations;
using HomeCleaning.Application.Common;
using HomeCleaning.Core.Enums;

namespace HomeCleaning.Application.Users;

// ---------- Admin quan ly nguoi dung (AD-01, D50) ----------

public class AdminUserQuery : PageQuery
{
    public UserRole? Role { get; set; }
    public bool? IsActive { get; set; }

    /// <summary>Tim theo ten, email hoac so dien thoai.</summary>
    [StringLength(100)]
    public string? Q { get; set; }
}

public class AdminUserListItem
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
    /// <summary>Trang thai duyet, chi co voi nhan vien.</summary>
    public WorkerApprovalStatus? ApprovalStatus { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>So lieu nhan vien de Admin can nhac truoc khi khoa.</summary>
public class AdminUserWorkerStats
{
    public WorkerApprovalStatus ApprovalStatus { get; set; }
    public int CompletedCount { get; set; }
    public int CancelledByWorkerCount { get; set; }
    public decimal AvgRating { get; set; }
    public int ReviewCount { get; set; }
    /// <summary>Viec dang nhan (Confirmed/InProgress).</summary>
    public int ActiveJobCount { get; set; }
}

public class AdminUserDetailDto : AdminUserListItem
{
    public string? Address { get; set; }
    public DateTime UpdatedAt { get; set; }
    /// <summary>Tong so don da dat (voi vai tro khach).</summary>
    public int BookingCount { get; set; }
    /// <summary>Don dang chay cua khach (Pending/Confirmed/InProgress).</summary>
    public int ActiveBookingCount { get; set; }
    public AdminUserWorkerStats? Worker { get; set; }
}
