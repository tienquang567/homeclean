namespace HomeCleaning.Core.Entities;

/// <summary>D06: chi giu BookingId; khach/nhan vien/dich vu suy ra qua Booking.</summary>
public class Review
{
    public int Id { get; set; }

    /// <summary>Duy nhat: moi don toi da mot danh gia.</summary>
    public int BookingId { get; set; }

    /// <summary>1..5 (CHECK constraint).</summary>
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public bool IsVisible { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Booking Booking { get; set; } = null!;
}
