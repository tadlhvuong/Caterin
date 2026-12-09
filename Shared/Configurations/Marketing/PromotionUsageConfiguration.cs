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
    public sealed class PromotionUsageConfiguration
    : IEntityTypeConfiguration<PromotionUsage>
    {
        public void Configure(EntityTypeBuilder<PromotionUsage> builder)
        {
            builder.ToTable("promotion_usages");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.UserId)
                .IsRequired();

            builder.Property(x => x.DiscountAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.Status)
                .HasConversion<short>()
                .IsRequired();

            builder.Property(x => x.CreatedAt)
                .IsRequired().HasColumnType("timestamp with time zone");

            builder.Property(x => x.AppliedAt).HasColumnType("timestamp with time zone");

            builder.Property(x => x.CancelledAt).HasColumnType("timestamp with time zone");

            // One usage record per promotion per order.
            builder.HasIndex(x => new
            {
                x.PromotionId,
                x.OrderId
            })
            .IsUnique();

            // Usage lookup by promotion and status.
            builder.HasIndex(x => new
            {
                x.PromotionId,
                x.Status
            });

            // Usage lookup by user, promotion and status.
            builder.HasIndex(x => new
            {
                x.UserId,
                x.PromotionId,
                x.Status
            });

            builder.HasIndex(x => x.OrderId);

            builder.HasOne(x => x.Promotion)
                .WithMany(x => x.PromotionUsages)
                .HasForeignKey(x => x.PromotionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.User)
                .WithMany(x => x.PromotionUsages)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Order)
                .WithMany(x => x.PromotionUsages)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
