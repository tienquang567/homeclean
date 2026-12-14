using HomeCleaning.Core.Entities;
using Microsoft.EntityFrameworkCore;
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

    /// <summary>Dung cho transaction (BeginTransactionAsync) va kiem tra ket noi.</summary>
    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
