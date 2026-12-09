using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Data.Entities.Marketing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Configurations.Marketing
{
    public sealed class CouponConfiguration
    : IEntityTypeConfiguration<Coupon>
    {
        public void Configure(EntityTypeBuilder<Coupon> builder)
        {
            builder.ToTable("coupons");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Code)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(255);

            builder.Property(x => x.Description)
                .HasMaxLength(1000);

            builder.Property(x => x.DiscountType)
                .HasConversion<short>()
                .IsRequired();

            builder.Property(x => x.DiscountValue)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.MaximumDiscountAmount)
                .HasPrecision(18, 2);

            builder.Property(x => x.MinimumOrderAmount)
                .HasPrecision(18, 2);

            builder.Property(x => x.MaximumShippingDiscount)
                .HasPrecision(18, 2);

            builder.Property(x => x.StartAt)
                .IsRequired().HasColumnType("timestamp without time zone");

            builder.Property(x => x.EndAt)
                .IsRequired().HasColumnType("timestamp without time zone");

            builder.Property(x => x.UsageLimit);

            builder.Property(x => x.UsageLimitPerUser);

            builder.Property(x => x.CanCombineWithPromotions)
                .IsRequired();

            builder.Property(x => x.IsPublished)
                .IsRequired();

            builder.Property(x => x.IsFeatured)
                .IsRequired();

            builder.Property(x => x.SortOrder)
                .IsRequired();

            builder.Property(x => x.IsDeleted)
                .IsRequired();

            builder.Property(x => x.CreatedAt)
                .IsRequired().HasColumnType("timestamp with time zone");

            builder.Property(x => x.UpdatedAt).HasColumnType("timestamp with time zone");

            // Unique coupon code, ignore soft-deleted records.
            builder.HasIndex(x => x.Code)
                .IsUnique()
                .HasFilter("\"IsDeleted\" = false");

            // Featured coupons.
            builder.HasIndex(x => new
            {
                x.IsPublished,
                x.IsFeatured,
                x.SortOrder
            })
            .HasFilter("\"IsDeleted\" = false");

            // Coupon validity period.
            builder.HasIndex(x => new
            {
                x.IsPublished,
                x.StartAt,
                x.EndAt
            })
            .HasFilter("\"IsDeleted\" = false");

            // Relationships
            builder.HasMany(x => x.CouponProducts)
                .WithOne(x => x.Coupon)
                .HasForeignKey(x => x.CouponId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.CouponCategories)
                .WithOne(x => x.Coupon)
                .HasForeignKey(x => x.CouponId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.CouponUsages)
                .WithOne(x => x.Coupon)
                .HasForeignKey(x => x.CouponId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
