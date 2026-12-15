using HomeCleaning.Core.Enums;

namespace HomeCleaning.Core.Entities;

/// <summary>Yeu cau nap/rut cua nhan vien (D56). So du chi doi khi Admin duyet.</summary>
public class WalletRequest
{
    public int Id { get; set; }
    public int WorkerId { get; set; }
    public WalletRequestType Type { get; set; }
    public decimal Amount { get; set; }
    public WalletRequestStatus Status { get; set; } = WalletRequestStatus.Pending;

    /// <summary>Tai khoan nhan tien luc gui yeu cau rut (snapshot tu ho so). Null khi nap.</summary>
    public string? BankInfo { get; set; }

    /// <summary>Ly do tu choi, nhan vien thay duoc.</summary>
    public string? AdminNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public int? ProcessedByUserId { get; set; }

    /// <summary>Hai lan bam duyet cung luc -> lan sau bi tu choi.</summary>
    public byte[] RowVersion { get; set; } = [];

    public WorkerProfile Worker { get; set; } = null!;
    public User? ProcessedByUser { get; set; }
}
