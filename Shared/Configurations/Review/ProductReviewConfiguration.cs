using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Data.Entities.ReturnRequest;
using Shared.Data.Entities.Review;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Configurations.Review
{
    public class ProductReviewConfiguration : IEntityTypeConfiguration<ProductReview>
    {
        public void Configure(EntityTypeBuilder<ProductReview> builder)
        {
            builder.ToTable("product_reviews");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.ProductId)
                .IsRequired();

            builder.Property(x => x.OrderItemId)
                .IsRequired();

            builder.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(450);

            builder.Property(x => x.Rating)
                .IsRequired();

            builder.Property(x => x.Title)
                .HasMaxLength(200);

            builder.Property(x => x.Content)
                .IsRequired()
                .HasMaxLength(2000);

            builder.Property(x => x.IsApproved)
                .HasDefaultValue(false);

            builder.Property(x => x.IsVerifiedPurchase)
                .HasDefaultValue(true);

            builder.Property(x => x.HelpfulCount)
                .HasDefaultValue(0);

            builder.Property(x => x.CreatedAt)
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            // Một OrderItem chỉ có một đánh giá
            builder.HasIndex(x => x.OrderItemId)
                .IsUnique()
                .HasDatabaseName("IX_ProductReviews_OrderItemId");

            builder.HasIndex(x => new { x.ProductId, x.IsApproved })
                .HasDatabaseName("IX_ProductReviews_ProductId_IsApproved");

            builder.HasIndex(x => new { x.UserId, x.CreatedAt })
                .HasDatabaseName("IX_ProductReviews_UserId_CreatedAt");

            builder.HasOne(x => x.OrderItem)
                .WithOne()
                .HasForeignKey<ProductReview>(x => x.OrderItemId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(x => x.Images)
                .WithOne(x => x.ProductReview)
                .HasForeignKey(x => x.ProductReviewId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_ProductReviews_Rating",
                    "\"Rating\" >= 1 AND \"Rating\" <= 5");

                table.HasCheckConstraint(
                    "CK_ProductReviews_HelpfulCount",
                    "\"HelpfulCount\" >= 0");
            });
        }
    }
}
