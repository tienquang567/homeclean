using System.ComponentModel.DataAnnotations;
using HomeCleaning.Core.Entities;

namespace HomeCleaning.Application.Auth;

/// <summary>Chi cho phep 2 loai tai khoan tu dang ky. Admin chi co tu seed (D24). v3: Worker = nhan vien.</summary>
public enum AccountType
{
    Customer = 1,
    Worker = 2
}

public static class ValidationPatterns
{
    // 8-100 ky tu, co it nhat 1 chu cai va 1 chu so
    public const string Password = @"^(?=.*\p{L})(?=.*\d).{8,100}$";
    public const string PasswordMessage = "Mật khẩu phải từ 8 đến 100 ký tự, gồm cả chữ và số.";

    // 0xxxxxxxxx hoac +84xxxxxxxxx (9-10 so sau tien to)
    public const string Phone = @"^(0|\+84)\d{9,10}$";
    public const string PhoneMessage = "Số điện thoại không hợp lệ (ví dụ 0912345678).";
}

public class RegisterRequest
{
    [Required(ErrorMessage = "Vui lòng chọn loại tài khoản.")]
    [EnumDataType(typeof(AccountType), ErrorMessage = "Loại tài khoản không hợp lệ.")]
    public AccountType? AccountType { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Họ tên từ 2 đến 100 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(256, ErrorMessage = "Email quá dài.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(ValidationPatterns.Phone, ErrorMessage = ValidationPatterns.PhoneMessage)]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [RegularExpression(ValidationPatterns.Password, ErrorMessage = ValidationPatterns.PasswordMessage)]
    public string Password { get; set; } = string.Empty;
}

public class LoginRequest
{
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    public string Password { get; set; } = string.Empty;
}

public class ChangePasswordRequest
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại.")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới.")]
    [RegularExpression(ValidationPatterns.Password, ErrorMessage = ValidationPatterns.PasswordMessage)]
    public string NewPassword { get; set; } = string.Empty;
}

public class UpdateProfileRequest
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Họ tên từ 2 đến 100 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(ValidationPatterns.Phone, ErrorMessage = ValidationPatterns.PhoneMessage)]
    public string Phone { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Địa chỉ tối đa 300 ký tự.")]
    public string? Address { get; set; }
}

/// <summary>Thong tin nguoi dung tra ve cho client. Khong bao gio chua PasswordHash.</summary>
public class UserDto
{
    public int Id { get; set; }
    public string Role { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Address { get; set; }

    /// <summary>Chi co voi nhan vien (Worker): Pending / Approved / Rejected / Suspended.</summary>
    public string? WorkerApprovalStatus { get; set; }

    /// <summary>Can nap san user.WorkerProfile neu la nhan vien.</summary>
    public static UserDto From(User u) => new()
    {
        Id = u.Id,
        Role = u.Role.ToString(),
        FullName = u.FullName,
        Email = u.Email,
        Phone = u.Phone,
        Address = u.Address,
        WorkerApprovalStatus = u.WorkerProfile?.ApprovalStatus.ToString()
    };
}

public class LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public UserDto User { get; set; } = new();
}
