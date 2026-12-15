using HomeCleaning.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HomeCleaning.Infrastructure.Data.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> b)
    {
        b.ToTable("Bookings", t =>
        {
            t.HasCheckConstraint("CK_Bookings_UnitPrice", "[UnitPrice] > 0");
            t.HasCheckConstraint("CK_Bookings_Quantity", "[Quantity] > 0");
            t.HasCheckConstraint("CK_Bookings_TotalPrice", "[TotalPrice] >= 0");
            t.HasCheckConstraint("CK_Bookings_Schedule", "[ScheduledEnd] > [ScheduledStart]");
            t.HasCheckConstraint("CK_Bookings_Location",
                "([Latitude] IS NULL AND [Longitude] IS NULL) OR ([Latitude] IS NOT NULL AND [Longitude] IS NOT NULL)");
        });
        b.HasKey(x => x.Id);

        b.Property(x => x.BookingCode).HasMaxLength(20).IsRequired();
        b.Property(x => x.ServiceName).HasMaxLength(150).IsRequired();
        b.Property(x => x.PricingType).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.UnitPrice).HasPrecision(18, 2);
        b.Property(x => x.Quantity).HasPrecision(10, 2);
        b.Property(x => x.TotalPrice).HasPrecision(18, 2);

        b.Property(x => x.AddressDetail).HasMaxLength(300).IsRequired();
        b.Property(x => x.ContactName).HasMaxLength(100).IsRequired();
        b.Property(x => x.ContactPhone).HasMaxLength(20).IsRequired();
        b.Property(x => x.Note).HasMaxLength(1000);

        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.CancelReason).HasMaxLength(500);
        b.Property(x => x.CancelledBy).HasConversion<string>().HasMaxLength(20);

        b.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.PaymentStatus).HasConversion<string>().HasMaxLength(20).IsRequired();

        b.Property(x => x.RowVersion).IsRowVersion();

        // Khong cascade: khong xoa cung du lieu da co don tham chieu (rule 12)
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        // D29: WorkerId null khi chua co nhan vien nhan; FK toi WorkerProfiles.UserId
        b.HasOne(x => x.Worker).WithMany().HasForeignKey(x => x.WorkerId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.District).WithMany().HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.BookingCode).IsUnique();
        b.HasIndex(x => new { x.WorkerId, x.ScheduledStart, x.Status });     // lich cua nhan vien + kiem tra trung lich khi nhan viec
        b.HasIndex(x => new { x.Status, x.DistrictId, x.ScheduledStart });   // danh sach viec moi theo khu vuc
        b.HasIndex(x => new { x.CustomerId, x.CreatedAt });                  // lich su don cua khach
        b.HasIndex(x => new { x.Status, x.ExpiresAt });                      // job nen het han don
        b.HasIndex(x => x.ServiceId);
    }
}

public class BookingStatusHistoryConfiguration : IEntityTypeConfiguration<BookingStatusHistory>
{
    public void Configure(EntityTypeBuilder<BookingStatusHistory> b)
    {
        b.ToTable("BookingStatusHistories");
        b.HasKey(x => x.Id);

        b.Property(x => x.OldStatus).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.NewStatus).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.Note).HasMaxLength(500);

        b.HasOne(x => x.Booking)
            .WithMany(bk => bk.StatusHistories)
            .HasForeignKey(x => x.BookingId)
            .OnDelete(DeleteBehavior.Restrict);

        // ChangedByUserId = null khi do He thong thuc hien (job nen)
        b.HasOne(x => x.ChangedByUser)
            .WithMany()
            .HasForeignKey(x => x.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.BookingId);
    }
}

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> b)
    {
        b.ToTable("Reviews", t => t.HasCheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Comment).HasMaxLength(1000);

        b.HasOne(x => x.Booking)
            .WithOne(bk => bk.Review)
            .HasForeignKey<Review>(x => x.BookingId)
            .OnDelete(DeleteBehavior.Restrict);

        // Moi don toi da mot danh gia
        b.HasIndex(x => x.BookingId).IsUnique();
    }
}
