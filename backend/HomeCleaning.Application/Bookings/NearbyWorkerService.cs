using System.ComponentModel.DataAnnotations;
using HomeCleaning.Application.Common;
using HomeCleaning.Application.Interfaces;
using HomeCleaning.Application.Wallet;
using HomeCleaning.Core.Entities;
using HomeCleaning.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Bookings;

public class NearbyWorkersQuery : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn khu vực.")]
    public int DistrictId { get; set; }

    [Required(ErrorMessage = "Vui lòng ghim vị trí trên bản đồ.")]
    public double? Latitude { get; set; }

    [Required(ErrorMessage = "Vui lòng ghim vị trí trên bản đồ.")]
    public double? Longitude { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        GeoRules.Validate(Latitude, Longitude, nameof(Latitude), nameof(Longitude));
}

/// <summary>Khach chi thay so luong va khoang cach gan dung, khong thay la ai, o dau (D57).</summary>
public class NearbyWorkersDto
{
    public double RadiusKm { get; set; }
    /// <summary>So nhan vien nhan viec o khu vuc nay (ke ca nguoi chua ghim vi tri).</summary>
    public int InDistrict { get; set; }
    public int WithinRadius { get; set; }
    public double? NearestKm { get; set; }
}

/// <summary>Goi y cho Admin goi dien nhac. He thong khong tu giao viec (D57).</summary>
public class NearestWorkerDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public decimal AvgRating { get; set; }
    public int ReviewCount { get; set; }
    public int CompletedCount { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    /// <summary>null khi don hoac nhan vien chua ghim vi tri.</summary>
    public double? DistanceKm { get; set; }
}

/// <summary>Nhan vien gan mot dia diem (D57).</summary>
public class NearbyWorkerService
{
    private const int MaxSuggestions = 5;

    private readonly IAppDbContext _db;
    private readonly BookingOptions _options;
    private readonly WalletOptions _wallet;

    public NearbyWorkerService(IAppDbContext db, BookingOptions options, WalletOptions wallet)
    {
        _db = db;
        _options = options;
        _wallet = wallet;
    }

    public async Task<NearbyWorkersDto> CountNearbyAsync(NearbyWorkersQuery query, CancellationToken ct)
    {
        var bases = await AbleToAccept(query.DistrictId)
            .Select(w => new { w.BaseLatitude, w.BaseLongitude }).ToListAsync(ct);

        // Lam mo noi xuat phat cua nhan vien: khach khong do nguoc ra duoc nha cua ho
        var distances = bases.Where(w => w.BaseLatitude != null && w.BaseLongitude != null)
            .Select(w => GeoRules.DistanceKm(query.Latitude, query.Longitude,
                GeoRules.Blur(w.BaseLatitude!.Value), GeoRules.Blur(w.BaseLongitude!.Value))!.Value)
            .ToList();
        return new NearbyWorkersDto
        {
            RadiusKm = _options.NearbyRadiusKm,
            InDistrict = bases.Count,
            WithinRadius = distances.Count(d => d <= _options.NearbyRadiusKm),
            NearestKm = distances.Count == 0 ? null : distances.Min()
        };
    }

    /// <summary>Toi da 5 nhan vien dang nhan duoc don nay, gan truoc. Chi co nghia khi don con cho nguoi nhan.</summary>
    public async Task<List<NearestWorkerDto>> NearestForBookingAsync(int bookingId, CancellationToken ct)
    {
        var b = await _db.Bookings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == bookingId, ct)
            ?? throw AppException.NotFound("Không tìm thấy đơn.");
        if (b.Status != BookingStatus.Pending) return [];

        var (start, end, buffer) = (b.ScheduledStart, b.ScheduledEnd, _options.TravelBufferMinutes);
        var workers = await AbleToAccept(b.DistrictId)
            // Bo nguoi trung lich (D32): cung cong thuc voi BookingRules.Overlaps
            .Where(w => !_db.Bookings.Any(o => o.WorkerId == w.UserId
                && (o.Status == BookingStatus.Confirmed || o.Status == BookingStatus.InProgress)
                && o.ScheduledStart < end.AddMinutes(buffer) && start < o.ScheduledEnd.AddMinutes(buffer)))
            .Select(w => new NearestWorkerDto
            {
                UserId = w.UserId,
                FullName = w.User.FullName,
                Phone = w.User.Phone,
                AvgRating = w.AvgRating,
                ReviewCount = w.ReviewCount,
                CompletedCount = w.CompletedCount,
                Latitude = w.BaseLatitude,
                Longitude = w.BaseLongitude
            })
            .ToListAsync(ct);

        foreach (var w in workers)
            w.DistanceKm = GeoRules.DistanceKm(b.Latitude, b.Longitude, w.Latitude, w.Longitude);
        return workers.OrderBy(w => w.DistanceKm ?? double.MaxValue)
            .ThenByDescending(w => w.AvgRating).ThenBy(w => w.UserId)
            .Take(MaxSuggestions).ToList();
    }

    // Da duyet, tai khoan dang mo, lam o khu vuc nay, chua cham muc no toi da
    private IQueryable<WorkerProfile> AbleToAccept(int districtId)
    {
        var minBalance = -_wallet.MaxDebt;
        return _db.WorkerProfiles.AsNoTracking().Where(w =>
            w.ApprovalStatus == WorkerApprovalStatus.Approved && w.User.IsActive
            && w.Areas.Any(a => a.DistrictId == districtId)
            && _db.WalletTransactions.Where(t => t.WorkerId == w.UserId).Sum(t => t.Amount) > minBalance);
    }
}
