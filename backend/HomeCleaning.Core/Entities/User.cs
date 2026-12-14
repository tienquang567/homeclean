using HomeCleaning.Core.Enums;

namespace HomeCleaning.Core.Entities;

public class User
{
    public int Id { get; set; }

    /// <summary>Vai tro (D16). Do server quyet dinh, khong lay tu client (D03).</summary>
    public UserRole Role { get; set; }

    public string FullName { get; set; } = string.Empty;

    /// <summary>Luon luu da chuan hoa (trim + chu thuong). Duy nhat.</summary>
    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string? Address { get; set; }

    public bool IsActive { get; set; } = true;
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutEnd { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public WorkerProfile? WorkerProfile { get; set; }
}
