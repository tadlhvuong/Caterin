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
    public class ProductRatingConfiguration : IEntityTypeConfiguration<ProductRating>
    {
        public void Configure(EntityTypeBuilder<ProductRating> builder)
        {
            builder.ToTable("product_ratings");

            builder.ToTable("ProductRatings", table =>
            {
                table.HasCheckConstraint(
                    "CK_ProductRatings_Rating",
                    "\"Rating\" >= 1 AND \"Rating\" <= 5");
            });

            builder.HasKey(x => x.Id);

            builder.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(450);

            builder.Property(x => x.Rating)
                .IsRequired();

            builder.Property(x => x.CreatedAt)
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            // Một người dùng chỉ đánh giá một lần cho một sản phẩm
            builder.HasIndex(x => new { x.ProductId, x.UserId })
                .IsUnique()
                .HasDatabaseName("IX_ProductRatings_ProductId_UserId");

            builder.HasIndex(x => new { x.ProductId, x.Rating })
                .HasDatabaseName("IX_ProductRatings_ProductId_Rating");

            builder.HasOne(x => x.Product)
                .WithMany()
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
