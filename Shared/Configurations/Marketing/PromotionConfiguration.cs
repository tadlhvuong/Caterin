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
    public sealed class PromotionConfiguration
    : IEntityTypeConfiguration<Promotion>
    {
        public void Configure(EntityTypeBuilder<Promotion> builder)
        {
            builder.ToTable("promotions");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(255);

            builder.Property(x => x.Description)
                .HasMaxLength(1000);

            builder.Property(x => x.PromotionType)
                .HasConversion<short>()
                .IsRequired();

            builder.Property(x => x.PromotionScope)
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

            builder.Property(x => x.BuyQuantity);

            builder.Property(x => x.GetQuantity);

            builder.Property(x => x.StartAt)
                .IsRequired().HasColumnType("timestamp without time zone");

            builder.Property(x => x.EndAt)
                .IsRequired().HasColumnType("timestamp without time zone");

            builder.Property(x => x.UsageLimit);

            builder.Property(x => x.UsageLimitPerUser);

            builder.Property(x => x.CanCombineWithCoupons)
                .IsRequired();

            builder.Property(x => x.CanCombineWithOtherPromotions)
                .IsRequired();

            builder.Property(x => x.IsPublished)
                .IsRequired();

            builder.Property(x => x.SortOrder)
                .IsRequired();

            builder.Property(x => x.IsDeleted)
                .IsRequired();

            builder.Property(x => x.CreatedAt)
                .IsRequired().HasColumnType("timestamp with time zone");

            builder.Property(x => x.UpdatedAt).HasColumnType("timestamp with time zone");

            // Published promotions.
            builder.HasIndex(x => new
            {
                x.IsPublished,
                x.SortOrder
            })
            .HasFilter("\"IsDeleted\" = false");

            // Promotion validity period.
            builder.HasIndex(x => new
            {
                x.IsPublished,
                x.StartAt,
                x.EndAt
            })
            .HasFilter("\"IsDeleted\" = false");

            // Filter promotions by type and scope.
            builder.HasIndex(x => new
            {
                x.PromotionType,
                x.PromotionScope
            })
            .HasFilter("\"IsDeleted\" = false");

            // Relationships.
            builder.HasMany(x => x.PromotionProducts)
                .WithOne(x => x.Promotion)
                .HasForeignKey(x => x.PromotionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.PromotionCategories)
                .WithOne(x => x.Promotion)
                .HasForeignKey(x => x.PromotionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.PromotionRewardProducts)
                .WithOne(x => x.Promotion)
                .HasForeignKey(x => x.PromotionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.PromotionUsages)
                .WithOne(x => x.Promotion)
                .HasForeignKey(x => x.PromotionId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
