using System.ComponentModel.DataAnnotations;
using System.Globalization;
using HomeCleaning.Application.Common;
using HomeCleaning.Core.Enums;

namespace HomeCleaning.Application.Wallet;

// ---------- Nhan vien (D56) ----------

public class WalletSummaryDto
{
    public decimal Balance { get; set; }
    /// <summary>No tu muc nay tro len thi khong nhan duoc viec moi (D57).</summary>
    public decimal MaxDebt { get; set; }
    public bool ReachedDebtLimit { get; set; }
    public decimal CommissionRate { get; set; }
    public decimal TotalCommission { get; set; }
    public decimal TotalGross { get; set; }
    public int SettledBookings { get; set; }
    public decimal TotalWithdrawn { get; set; }
    public decimal PendingDeposit { get; set; }
    public decimal PendingWithdrawal { get; set; }
    public decimal MinRequestAmount { get; set; }
    /// <summary>Tai khoan nhan tien rut (tu ho so nhan vien).</summary>
    public string? BankInfo { get; set; }
    /// <summary>Tai khoan HomeClean de chuyen tien nap.</summary>
    public string PlatformBankInfo { get; set; } = string.Empty;
}

public class CreateWalletRequest : IValidatableObject
{
    [Required(ErrorMessage = "Vui lòng chọn nạp hoặc rút.")]
    public WalletRequestType? Type { get; set; }

    public decimal Amount { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var options = (WalletOptions)validationContext.GetService(typeof(WalletOptions))!;
        if (Amount != decimal.Truncate(Amount))
            yield return new ValidationResult("Số tiền phải là số nguyên (đồng).", [nameof(Amount)]);
        else if (Amount < options.MinRequestAmount || Amount > WalletOptions.MaxRequestAmount)
            yield return new ValidationResult(
                $"Số tiền từ {Money(options.MinRequestAmount)} đến {Money(WalletOptions.MaxRequestAmount)} đ.", [nameof(Amount)]);
    }

    internal static string Money(decimal value) =>
        value.ToString("#,##0", CultureInfo.InvariantCulture).Replace(',', '.');
}

public class WalletTransactionDto
{
    public int Id { get; set; }
    public WalletTransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public int? BookingId { get; set; }
    public string? BookingCode { get; set; }
    public string? ServiceName { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal CommissionRate { get; set; }
    public decimal CommissionAmount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class WalletRequestDto
{
    public int Id { get; set; }
    public WalletRequestType Type { get; set; }
    public decimal Amount { get; set; }
    public WalletRequestStatus Status { get; set; }
    public string? BankInfo { get; set; }
    public string? AdminNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
}

// ---------- Admin (D56) ----------

public class AdminWalletSummaryDto
{
    public decimal CommissionRate { get; set; }
    public decimal TotalCommission { get; set; }
    /// <summary>Hoa hong tu dau thang nay (gio Viet Nam).</summary>
    public decimal MonthCommission { get; set; }
    public decimal TotalGross { get; set; }
    public int SettledBookings { get; set; }
    /// <summary>Tong cac vi dang duong: tien HomeClean con giu cua nhan vien.</summary>
    public decimal OwedToWorkers { get; set; }
    /// <summary>Tong cac vi dang am (ghi so duong): hoa hong nhan vien con no.</summary>
    public decimal OwedByWorkers { get; set; }
    public int PendingRequests { get; set; }
    public int PendingTransfers { get; set; }
}

public class AdminWalletRequestQuery : PageQuery
{
    public WalletRequestStatus? Status { get; set; }
}

public class AdminWalletRequestDto : WalletRequestDto
{
    public int WorkerId { get; set; }
    public string WorkerName { get; set; } = string.Empty;
    public string WorkerPhone { get; set; } = string.Empty;
    /// <summary>So du hien tai cua nhan vien, de Admin doi chieu khi duyet.</summary>
    public decimal Balance { get; set; }
}

public class RejectWalletRequest
{
    [Required(ErrorMessage = "Vui lòng nhập lý do từ chối.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "Lý do từ 5 đến 500 ký tự.")]
    public string Reason { get; set; } = string.Empty;
}

public class AdminWalletTransactionQuery : PageQuery
{
    public int? WorkerId { get; set; }
}

public class AdminWalletTransactionDto : WalletTransactionDto
{
    public int WorkerId { get; set; }
    public string WorkerName { get; set; } = string.Empty;
}

public class AdminWorkerWalletDto
{
    public int WorkerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public decimal TotalCommission { get; set; }
    public int SettledBookings { get; set; }
}
