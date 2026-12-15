using HomeCleaning.Application.Interfaces;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Bookings;

/// <summary>
/// Job het han don (BK-07, D47): don Pending qua ExpiresAt -> Expired, nguoi doi = He thong (null).
/// Luu tung don: don nao vua bi nhan / huy dung luc (RowVersion) thi bo qua, luot sau xet lai.
/// </summary>
public class BookingExpiryService
{
    public const int BatchSize = 200;

    private readonly IAppDbContext _db;
    private readonly TimeProvider _time;

    public BookingExpiryService(IAppDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    /// <summary>Tra ve so don da chuyen sang Expired trong luot nay.</summary>
    public async Task<int> ExpireDueAsync(CancellationToken ct)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var dueIds = await _db.Bookings.AsNoTracking()
            .Where(b => b.Status == BookingStatus.Pending && b.ExpiresAt <= now)
            .OrderBy(b => b.ExpiresAt).ThenBy(b => b.Id)
            .Select(b => b.Id)
            .Take(BatchSize)
            .ToListAsync(ct);

        var expired = 0;
        foreach (var id in dueIds)
        {
            try
            {
                // Doc lai tung don: neu vua co nguoi nhan / khach vua huy thi dieu kien khong con dung -> bo qua
                var booking = await _db.Bookings.FirstOrDefaultAsync(
                    b => b.Id == id && b.Status == BookingStatus.Pending && b.ExpiresAt <= now, ct);
                if (booking is null) continue;

                BookingStateMachine.Transition(booking, BookingStatus.Expired, null, "Hết hạn: chưa có nhân viên nhận", now);
                await _db.SaveChangesAsync(ct);
                expired++;
            }
            catch (DbUpdateConcurrencyException)
            {
                // Bi chen ngang giua luc doc va luc luu: bo qua don nay
            }
            finally
            {
                _db.ChangeTracker.Clear(); // don loi khong bi luu lai o lan SaveChanges ke tiep
            }
        }
        return expired;
    }
}
