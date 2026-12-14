namespace HomeCleaning.Core.Enums;

/// <summary>Vai tro cua tai khoan (D16: dung enum, khong co bang Roles). Luu trong DB dang chuoi.
/// v3 (D28): Worker = "Nhan vien" tu nhan viec, thay cho Provider.</summary>
public enum UserRole
{
    Customer = 1,
    Worker = 2,
    Admin = 3
}
