namespace HomeCleaning.Core.Enums;

/// <summary>Loai giao dich vi (D56). Amount am = tru vi, duong = cong vi.</summary>
public enum WalletTransactionType
{
    /// <summary>Don tien mat: nhan vien da cam du tien, vi bi tru hoa hong.</summary>
    CashCommission = 1,
    /// <summary>Don chuyen khoan: HomeClean da nhan tien, vi duoc cong phan con lai sau hoa hong.</summary>
    TransferIncome = 2,
    Deposit = 3,
    Withdrawal = 4
}

public enum WalletRequestType
{
    Deposit = 1,
    Withdrawal = 2
}

public enum WalletRequestStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}
