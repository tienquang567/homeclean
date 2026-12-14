using HomeCleaning.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HomeCleaning.Infrastructure.Data.Configurations;

/// <summary>Khu vuc phuc vu. Seed 12 khu noi thanh Ha Noi (DECISIONS.md muc 4).</summary>
public class DistrictConfiguration : IEntityTypeConfiguration<District>
{
    public void Configure(EntityTypeBuilder<District> b)
    {
        b.ToTable("Districts");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.City).HasMaxLength(100).IsRequired();
        b.HasIndex(x => new { x.City, x.Name }).IsUnique();

        const string city = "Hà Nội";
        string[] names =
        [
            "Ba Đình", "Hoàn Kiếm", "Hai Bà Trưng", "Đống Đa", "Tây Hồ", "Cầu Giấy",
            "Thanh Xuân", "Hoàng Mai", "Long Biên", "Nam Từ Liêm", "Bắc Từ Liêm", "Hà Đông"
        ];
        b.HasData(names.Select((name, i) => new District { Id = i + 1, Name = name, City = city }));
    }
}

/// <summary>Danh muc dich vu. Seed 5 danh muc mau.</summary>
public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.ToTable("Categories");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.Property(x => x.ImageUrl).HasMaxLength(500);
        b.HasIndex(x => x.Name).IsUnique();

        // HasData can gia tri co dinh (khong dung DateTime.UtcNow) de migration on dinh
        var seededAt = new DateTime(2026, 12, 13, 0, 0, 0, DateTimeKind.Utc);
        b.HasData(
            new Category { Id = 1, Name = "Dọn dẹp nhà theo giờ", Description = "Dọn dẹp, lau chùi, sắp xếp nhà cửa theo giờ linh hoạt.", IsActive = true, CreatedAt = seededAt },
            new Category { Id = 2, Name = "Tổng vệ sinh nhà cửa", Description = "Vệ sinh toàn diện nhà ở: sàn nhà, cửa kính, nhà bếp, nhà vệ sinh.", IsActive = true, CreatedAt = seededAt },
            new Category { Id = 3, Name = "Vệ sinh máy lạnh - điều hòa", Description = "Vệ sinh, bảo dưỡng máy lạnh và điều hòa định kỳ.", IsActive = true, CreatedAt = seededAt },
            new Category { Id = 4, Name = "Giặt sofa - nệm - thảm", Description = "Giặt hấp, khử khuẩn sofa, nệm, thảm tại nhà.", IsActive = true, CreatedAt = seededAt },
            new Category { Id = 5, Name = "Vệ sinh sau xây dựng", Description = "Dọn dẹp bụi bẩn, vật liệu sau khi xây dựng hoặc sửa chữa.", IsActive = true, CreatedAt = seededAt });
    }
}
