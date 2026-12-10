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
    public class ProductReviewImageConfiguration : IEntityTypeConfiguration<ProductReviewImage>
    {
        public void Configure(EntityTypeBuilder<ProductReviewImage> builder)
        {
            builder.ToTable("product_review_images");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.ProductReviewId)
                .IsRequired();

            builder.Property(x => x.ImageUrl)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(x => x.CreatedAt)
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            builder.HasIndex(x => x.ProductReviewId)
                .HasDatabaseName("IX_ProductReviewImages_ProductReviewId");

            builder.HasOne(x => x.ProductReview)
                .WithMany(x => x.Images)
                .HasForeignKey(x => x.ProductReviewId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
