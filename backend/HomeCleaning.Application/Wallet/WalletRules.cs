using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;

namespace HomeCleaning.Application.Wallet;

/// <summary>Tham so vi (D56), doc tu appsettings muc "Wallet".</summary>
public class WalletOptions
{
    public const decimal MaxRequestAmount = 100_000_000m;

    /// <summary>Ti le hoa hong cua HomeClean tren moi don (0.05 = 5%).</summary>
    public decimal CommissionRate { get; set; } = 0.05m;
    public decimal MinRequestAmount { get; set; } = 50_000m;

    /// <summary>Muc no vi toi da (D57): so du &lt;= -MaxDebt thi khong nhan duoc viec moi.</summary>
    public decimal MaxDebt { get; set; } = 1_000_000m;

    /// <summary>Tai khoan HomeClean: khach chuyen tien don, nhan vien chuyen tien nap vi.</summary>
    public string PlatformBankInfo { get; set; } = string.Empty;

    public void Validate()
    {
        if (CommissionRate is <= 0 or >= 1)
            throw new InvalidOperationException("Wallet:CommissionRate phai lon hon 0 va nho hon 1 (vi du 0.05 = 5%).");
        if (MaxDebt <= 0)
            throw new InvalidOperationException("Wallet:MaxDebt phai lon hon 0.");
    }
}

/// <summary>Moi phep tinh hoa hong nam o day (D56).</summary>
public static class WalletRules
{
    public static decimal Commission(decimal total, decimal rate) =>
        Math.Round(total * rate, 0, MidpointRounding.AwayFromZero);

    public static bool ReachedDebtLimit(decimal balance, decimal maxDebt) => balance <= -maxDebt;

    /// <summary>
    /// Giao dich quyet toan mot don: tien mat -> tru hoa hong (nhan vien da cam du tien);
    /// chuyen khoan -> cong phan con lai (HomeClean dang giu tien).
    /// </summary>
    public static WalletTransaction Settle(Booking booking, decimal rate, DateTime nowUtc)
    {
        var workerId = booking.WorkerId ?? throw new InvalidOperationException("Don chua co nhan vien, khong quyet toan duoc.");
        var commission = Commission(booking.TotalPrice, rate);
        var cash = booking.PaymentMethod == PaymentMethod.Cash;
        return new WalletTransaction
        {
            WorkerId = workerId,
            Booking = booking,
            Type = cash ? WalletTransactionType.CashCommission : WalletTransactionType.TransferIncome,
            Amount = cash ? -commission : booking.TotalPrice - commission,
            GrossAmount = booking.TotalPrice,
            CommissionRate = rate,
            CommissionAmount = commission,
            CreatedAt = nowUtc
        };
    }

    public static WalletTransaction FromRequest(WalletRequest request, DateTime nowUtc) => new()
    {
        WorkerId = request.WorkerId,
        Request = request,
        Type = request.Type == WalletRequestType.Deposit ? WalletTransactionType.Deposit : WalletTransactionType.Withdrawal,
        Amount = request.Type == WalletRequestType.Deposit ? request.Amount : -request.Amount,
        CreatedAt = nowUtc
    };

    /// <summary>
    /// Hoa hong hien tren chi tiet don: so da tinh that; chua quyet toan -> du kien;
    /// don hoan thanh truoc khi co vi (khong hoi to) -> 0.
    /// </summary>
    public static decimal DisplayCommission(Booking booking, decimal? settled, decimal rate)
    {
        if (settled is { } real) return real;
        var waiting = booking.Status != BookingStatus.Completed || AwaitingTransfer(booking);
        return waiting ? Commission(booking.TotalPrice, rate) : 0;
    }

    /// <summary>Viec da xong, khach tra chuyen khoan, Admin chua xac nhan da nhan tien.</summary>
    public static bool AwaitingTransfer(Booking b) =>
        b is { Status: BookingStatus.Completed, PaymentMethod: PaymentMethod.BankTransfer, PaymentStatus: PaymentStatus.Unpaid };
}
