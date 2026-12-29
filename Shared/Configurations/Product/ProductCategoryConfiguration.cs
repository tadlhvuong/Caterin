using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Data.Entities.Product;

namespace Shared.Configurations.Product
{
    public class ProductCategoryConfiguration : IEntityTypeConfiguration<ProductCategory>
    {
        public void Configure(EntityTypeBuilder<ProductCategory> builder)
        {
            builder.ToTable("ProductCategories");

            builder.HasKey(x => new
            {
                x.Id
            });

            builder.Property(x => x.Name).IsRequired().HasMaxLength(150);

            builder.Property(x => x.Slug).IsRequired().HasMaxLength(180);

            builder.Property(x => x.Description).HasMaxLength(500);

            builder.Property(x => x.SeoTitle).HasMaxLength(180);

            builder.Property(x => x.SeoDescription).HasMaxLength(320);

            builder.Property(x => x.SeoKeywords).HasMaxLength(500);

            builder.Property(x => x.CanonicalUrl).HasMaxLength(500);

            builder.Property(x => x.NoIndex).HasDefaultValue(false);

            builder.Property(x => x.IsActive).HasDefaultValue(true);

            builder.Property(x => x.IsDeleted).HasDefaultValue(false);

            builder.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone");

            builder.HasIndex(x => x.Slug).IsUnique().HasFilter("\"IsDeleted\" = false");

            builder.HasIndex(x => x.IsActive);

            builder.HasIndex(x => x.DisplayOrder);
        }
    }
}