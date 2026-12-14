using HomeCleaning.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HomeCleaning.Infrastructure.Data.Configurations;

/// <summary>Dich vu do Admin quan ly (D28, D30): khong co ProviderId, khong co duyet dich vu.</summary>
public class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> b)
    {
        b.ToTable("Services", t =>
        {
            t.HasCheckConstraint("CK_Services_Price", "[Price] > 0");
            t.HasCheckConstraint("CK_Services_DurationMinutes", "[DurationMinutes] > 0");
            t.HasCheckConstraint("CK_Services_Quantity",
                "([MinQuantity] IS NULL OR [MinQuantity] > 0) AND ([MaxQuantity] IS NULL OR [MaxQuantity] > 0) " +
                "AND ([MinQuantity] IS NULL OR [MaxQuantity] IS NULL OR [MaxQuantity] >= [MinQuantity])");
        });
        b.HasKey(x => x.Id);

        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.Description).HasMaxLength(4000).IsRequired();
        b.Property(x => x.PricingType).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.Price).HasPrecision(18, 2);
        b.Property(x => x.MinQuantity).HasPrecision(10, 2);
        b.Property(x => x.MaxQuantity).HasPrecision(10, 2);
        b.Property(x => x.ImageUrl).HasMaxLength(500);

        b.HasOne(x => x.Category)
            .WithMany(c => c.Services)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Danh sach dich vu cong khai: loc theo IsActive + danh muc
        b.HasIndex(x => new { x.IsActive, x.CategoryId });
    }
}
