using HomeCleaning.Application.Interfaces;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Infrastructure.Data;

/// <summary>
/// Seed du lieu phu thuoc cau hinh/bi mat. Danh muc va khu vuc nam trong migration (HasData);
/// tai khoan Admin duoc tao o day vi mat khau phai bam luc chay va khong duoc nam trong Git (D03).
/// </summary>
public static class DbSeeder
{
    /// <returns>true neu da tao Admin moi; false neu da co Admin hoac thieu cau hinh.</returns>
    public static async Task<bool> SeedAdminAsync(
        AppDbContext db, IPasswordService passwords,
        string? email, string? password, string? fullName,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return false;

        if (await db.Users.AnyAsync(u => u.Role == UserRole.Admin, ct))
            return false;

        var now = DateTime.UtcNow;
        db.Users.Add(new User
        {
            Role = UserRole.Admin,
            FullName = string.IsNullOrWhiteSpace(fullName) ? "Quản trị viên" : fullName.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            Phone = "0000000000",
            PasswordHash = passwords.Hash(password),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        });
        await db.SaveChangesAsync(ct);
        return true;
    }
}
