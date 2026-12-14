namespace HomeCleaning.Core.Enums;

/// <summary>Trang thai don dat (v3, D31). Chuyen trang thai hop le: muc 4 file Thiet_ke_v3_mo_hinh_dieu_phoi.md.</summary>
public enum BookingStatus
{
    /// <summary>Dang tim nhan vien (chua ai nhan).</summary>
    Pending = 1,
    /// <summary>Da co nhan vien nhan.</summary>
    Confirmed = 2,
    InProgress = 3,
    Completed = 4,
    Cancelled = 5,
    Expired = 6
}

/// <summary>Ai da huy don.</summary>
public enum CancelledBy
{
    Customer = 1,
    Worker = 2,
    Admin = 3,
    System = 4
}

public enum PaymentMethod
{
    Cash = 1,
    BankTransfer = 2
}

/// <summary>D10: khong co bang Payments; nhan vien danh dau da thu tien tren don.</summary>
public enum PaymentStatus
{
    Unpaid = 1,
    Paid = 2
}
