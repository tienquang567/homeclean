using HomeCleaning.Core.Enums;

namespace HomeCleaning.Core.Entities;

public class BookingStatusHistory
{
    public int Id { get; set; }
    public int BookingId { get; set; }

    /// <summary>Null khi la dong dau tien (luc tao don).</summary>
    public BookingStatus? OldStatus { get; set; }
    public BookingStatus NewStatus { get; set; }

    /// <summary>Null khi do He thong thuc hien (job nen).</summary>
    public int? ChangedByUserId { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }

    public Booking Booking { get; set; } = null!;
    public User? ChangedByUser { get; set; }
}
