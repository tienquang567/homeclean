using HomeCleaning.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace HomeCleaning.Application.Interfaces;

/// <summary>
/// Cong vao co so du lieu cho cac Service (D17: khong viet Repository rieng, dung thang DbContext).
/// Dinh nghia o Application de Application khong phu thuoc Infrastructure; AppDbContext hien thuc o Infrastructure.
/// </summary>
public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<WorkerProfile> WorkerProfiles { get; }
    DbSet<WorkerArea> WorkerAreas { get; }
    DbSet<District> Districts { get; }
    DbSet<Category> Categories { get; }
    DbSet<Service> Services { get; }
    DbSet<Booking> Bookings { get; }
    DbSet<BookingStatusHistory> BookingStatusHistories { get; }
    DbSet<Review> Reviews { get; }
    DbSet<WalletTransaction> WalletTransactions { get; }
    DbSet<WalletRequest> WalletRequests { get; }

    /// <summary>Dung cho transaction (BeginTransactionAsync) va kiem tra ket noi.</summary>
    DatabaseFacade Database { get; }

    /// <summary>Dung o job nen (D47) de bo cac thay doi chua luu duoc sau moi don.</summary>
    ChangeTracker ChangeTracker { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
