using HomeCleaning.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HomeCleaning.Infrastructure.Data.Configurations;

public class WalletTransactionConfiguration : IEntityTypeConfiguration<WalletTransaction>
{
    public void Configure(EntityTypeBuilder<WalletTransaction> b)
    {
        b.ToTable("WalletTransactions", t =>
        {
            t.HasCheckConstraint("CK_WalletTransactions_Amount", "[Amount] <> 0");
            // Moi giao dich den tu dung mot nguon: mot don hoac mot yeu cau nap/rut
            t.HasCheckConstraint("CK_WalletTransactions_Source",
                "([BookingId] IS NOT NULL AND [RequestId] IS NULL) OR ([BookingId] IS NULL AND [RequestId] IS NOT NULL)");
        });
        b.HasKey(x => x.Id);

        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.Amount).HasPrecision(18, 2);
        b.Property(x => x.GrossAmount).HasPrecision(18, 2);
        b.Property(x => x.CommissionRate).HasPrecision(5, 4);
        b.Property(x => x.CommissionAmount).HasPrecision(18, 2);

        b.HasOne(x => x.Worker).WithMany().HasForeignKey(x => x.WorkerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Booking).WithMany().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Request).WithMany().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Restrict);

        // Moi don / moi yeu cau chi duoc tinh vao vi mot lan (D56)
        b.HasIndex(x => x.BookingId).IsUnique();
        b.HasIndex(x => x.RequestId).IsUnique();
        b.HasIndex(x => new { x.WorkerId, x.CreatedAt });
    }
}

public class WalletRequestConfiguration : IEntityTypeConfiguration<WalletRequest>
{
    public void Configure(EntityTypeBuilder<WalletRequest> b)
    {
        b.ToTable("WalletRequests", t => t.HasCheckConstraint("CK_WalletRequests_Amount", "[Amount] > 0"));
        b.HasKey(x => x.Id);

        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.Amount).HasPrecision(18, 2);
        b.Property(x => x.BankInfo).HasMaxLength(500);
        b.Property(x => x.AdminNote).HasMaxLength(500);
        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasOne(x => x.Worker).WithMany().HasForeignKey(x => x.WorkerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ProcessedByUser).WithMany().HasForeignKey(x => x.ProcessedByUserId).OnDelete(DeleteBehavior.Restrict);

        // Moi nhan vien toi da mot yeu cau dang cho cho moi loai, ke ca khi bam hai lan cung luc
        b.HasIndex(x => new { x.WorkerId, x.Type }).IsUnique().HasFilter("[Status] = 'Pending'");
        b.HasIndex(x => new { x.Status, x.CreatedAt });
    }
}
