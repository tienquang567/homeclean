using HomeCleaning.Core.Enums;

namespace HomeCleaning.Core.Entities;

/// <summary>So vi cua nhan vien (D56): chi them, khong sua/xoa. So du = tong Amount.</summary>
public class WalletTransaction
{
    public int Id { get; set; }

    /// <summary>FK toi WorkerProfiles.UserId.</summary>
    public int WorkerId { get; set; }
    public WalletTransactionType Type { get; set; }

    /// <summary>So tien vi thay doi: am = tru, duong = cong.</summary>
    public decimal Amount { get; set; }

    // --- Chi co khi giao dich den tu mot don ---
    public int? BookingId { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal CommissionRate { get; set; }
    public decimal CommissionAmount { get; set; }

    // --- Chi co khi giao dich den tu yeu cau nap/rut da duyet ---
    public int? RequestId { get; set; }

    public DateTime CreatedAt { get; set; }

    public WorkerProfile Worker { get; set; } = null!;
    public Booking? Booking { get; set; }
    public WalletRequest? Request { get; set; }
}
