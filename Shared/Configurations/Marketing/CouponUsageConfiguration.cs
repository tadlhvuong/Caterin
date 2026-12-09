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
    public sealed class CouponUsageConfiguration
    : IEntityTypeConfiguration<CouponUsage>
    {
        public void Configure(EntityTypeBuilder<CouponUsage> builder)
        {
            builder.ToTable("coupon_usages");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(450);

            builder.Property(x => x.DiscountAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.Status)
                .HasConversion<short>()
                .IsRequired();

            builder.Property(x => x.UsedAt)
                .IsRequired().HasColumnType("timestamp with time zone");

            builder.HasOne(x => x.Coupon)
                .WithMany(x => x.CouponUsages)
                .HasForeignKey(x => x.CouponId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.User)
                .WithMany(x => x.CouponUsages)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Order)
                .WithOne(x => x.CouponUsage)
                .HasForeignKey<CouponUsage>(x => x.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            // One coupon usage per order.
            builder.HasIndex(x => x.OrderId)
                .IsUnique();

            // Check usage limit per user.
            builder.HasIndex(x => new
            {
                x.CouponId,
                x.UserId,
                x.Status
            });

            // Count active usages.
            builder.HasIndex(x => new
            {
                x.CouponId,
                x.Status
            });
        }
    }
}
