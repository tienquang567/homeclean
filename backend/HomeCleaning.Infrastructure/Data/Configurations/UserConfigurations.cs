using HomeCleaning.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HomeCleaning.Infrastructure.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("Users");
        b.HasKey(x => x.Id);

        b.Property(x => x.Role).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.FullName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Email).HasMaxLength(256).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(20).IsRequired();
        b.Property(x => x.PasswordHash).HasMaxLength(512).IsRequired();
        b.Property(x => x.AvatarUrl).HasMaxLength(500);
        b.Property(x => x.Address).HasMaxLength(300);

        // Email duy nhat (da duoc chuan hoa chu thuong truoc khi luu)
        b.HasIndex(x => x.Email).IsUnique();
        b.HasIndex(x => x.Role);
    }
}

public class WorkerProfileConfiguration : IEntityTypeConfiguration<WorkerProfile>
{
    public void Configure(EntityTypeBuilder<WorkerProfile> b)
    {
        b.ToTable("WorkerProfiles", t =>
        {
            t.HasCheckConstraint("CK_WorkerProfiles_ExperienceYears", "[ExperienceYears] >= 0");
            t.HasCheckConstraint("CK_WorkerProfiles_AvgRating", "[AvgRating] >= 0 AND [AvgRating] <= 5");
            t.HasCheckConstraint("CK_WorkerProfiles_BaseLocation",
                "([BaseLatitude] IS NULL AND [BaseLongitude] IS NULL) OR ([BaseLatitude] IS NOT NULL AND [BaseLongitude] IS NOT NULL)");
        });

        // D29: khoa chinh chinh la UserId (1-1 voi Users)
        b.HasKey(x => x.UserId);
        b.HasOne(x => x.User)
            .WithOne(u => u.WorkerProfile)
            .HasForeignKey<WorkerProfile>(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Property(x => x.Introduction).HasMaxLength(2000).IsRequired();
        b.Property(x => x.BankInfo).HasMaxLength(500);
        b.Property(x => x.ApprovalStatus).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.AdminNote).HasMaxLength(1000);
        b.Property(x => x.AvgRating).HasPrecision(3, 2);

        b.HasIndex(x => x.ApprovalStatus);
    }
}

public class WorkerAreaConfiguration : IEntityTypeConfiguration<WorkerArea>
{
    public void Configure(EntityTypeBuilder<WorkerArea> b)
    {
        b.ToTable("WorkerAreas");
        b.HasKey(x => new { x.WorkerId, x.DistrictId });   // D30

        b.HasOne(x => x.Worker)
            .WithMany(w => w.Areas)
            .HasForeignKey(x => x.WorkerId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.District)
            .WithMany()
            .HasForeignKey(x => x.DistrictId)
            .OnDelete(DeleteBehavior.Restrict);

        // Tim nhan vien theo khu vuc (danh sach viec moi)
        b.HasIndex(x => x.DistrictId);
    }
}
