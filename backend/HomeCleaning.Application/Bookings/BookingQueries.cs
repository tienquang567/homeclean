using HomeCleaning.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Bookings;

/// <summary>Truy van dung chung cho phia khach va phia nhan vien.</summary>
public static class BookingQueries
{
    /// <summary>Lich su trang thai cua mot don, cu nhat truoc.</summary>
    public static Task<List<BookingHistoryDto>> LoadHistoryAsync(IAppDbContext db, int bookingId, CancellationToken ct) =>
        db.BookingStatusHistories.AsNoTracking()
            .Where(h => h.BookingId == bookingId)
            .OrderBy(h => h.CreatedAt).ThenBy(h => h.Id)
            .Select(h => new BookingHistoryDto
            {
                OldStatus = h.OldStatus,
                NewStatus = h.NewStatus,
                ChangedByRole = h.ChangedByUser != null ? h.ChangedByUser.Role : null,
                Note = h.Note,
                CreatedAt = h.CreatedAt
            })
            .ToListAsync(ct);
}
