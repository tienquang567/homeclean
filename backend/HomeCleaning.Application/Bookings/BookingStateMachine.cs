using HomeCleaning.Application.Common;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;

namespace HomeCleaning.Application.Bookings;

/// <summary>
/// Noi DUY NHAT doi trang thai don (D31, D42, quy tac 4 DECISIONS): kiem tra chuyen hop le theo bang muc 4 thiet ke v3
/// va ghi BookingStatusHistories. Service goi SaveChangesAsync mot lan -> don + lich su luu trong cung transaction.
/// Dieu kien rieng (ai duoc lam, moc gio) do service kiem tra truoc khi goi.
/// </summary>
public static class BookingStateMachine
{
    private static readonly Dictionary<BookingStatus, BookingStatus[]> Allowed = new()
    {
        [BookingStatus.Pending] = [BookingStatus.Confirmed, BookingStatus.Cancelled, BookingStatus.Expired],
        [BookingStatus.Confirmed] = [BookingStatus.Pending, BookingStatus.InProgress, BookingStatus.Cancelled],
        [BookingStatus.InProgress] = [BookingStatus.Completed],
        [BookingStatus.Completed] = [],
        [BookingStatus.Cancelled] = [],
        [BookingStatus.Expired] = []
    };

    public static bool CanTransition(BookingStatus from, BookingStatus to) =>
        Allowed.TryGetValue(from, out var targets) && targets.Contains(to);

    /// <summary>Don moi: trang thai Pending + dong lich su dau tien (OldStatus = null).</summary>
    public static void Start(Booking booking, int actorUserId, DateTime nowUtc)
    {
        booking.Status = BookingStatus.Pending;
        booking.CreatedAt = nowUtc;
        booking.UpdatedAt = nowUtc;
        booking.StatusHistories.Add(new BookingStatusHistory
        {
            OldStatus = null,
            NewStatus = BookingStatus.Pending,
            ChangedByUserId = actorUserId,
            Note = "Khách tạo đơn",
            CreatedAt = nowUtc
        });
    }

    /// <summary>Chuyen trang thai; sai bang chuyen -> 409 BOOKING_INVALID_TRANSITION. actorUserId = null khi la he thong.</summary>
    public static void Transition(Booking booking, BookingStatus to, int? actorUserId, string? note, DateTime nowUtc)
    {
        if (!CanTransition(booking.Status, to))
            throw InvalidTransition();

        booking.StatusHistories.Add(new BookingStatusHistory
        {
            BookingId = booking.Id,
            OldStatus = booking.Status,
            NewStatus = to,
            ChangedByUserId = actorUserId,
            Note = note,
            CreatedAt = nowUtc
        });
        booking.Status = to;
        booking.UpdatedAt = nowUtc;
    }

    public static AppException InvalidTransition(string? message = null) => AppException.Conflict("BOOKING_INVALID_TRANSITION",
        message ?? "Không thể thực hiện thao tác ở trạng thái hiện tại của đơn.");
}
