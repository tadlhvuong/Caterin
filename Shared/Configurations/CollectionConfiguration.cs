using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Data.Entities.Catelog;
using Shared.Data.Entities.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Configurations
{
    public class CollectionConfiguration : IEntityTypeConfiguration<Collection>
    {
        public void Configure(EntityTypeBuilder<Collection> builder)
        {
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(x => x.Slug)
                .IsRequired()
                .HasMaxLength(180);

            builder.Property(x => x.Description)
                .HasMaxLength(500);

            builder.Property(x => x.ImageUrl)
                .HasMaxLength(500);

            builder.Property(x => x.SeoTitle)
                .HasMaxLength(180);

            builder.Property(x => x.SeoDescription)
                .HasMaxLength(320);

            builder.Property(x => x.SeoKeywords)
                .HasMaxLength(500);

            builder.Property(x => x.CanonicalUrl).HasMaxLength(500);

            builder.Property(x => x.NoIndex).HasDefaultValue(false);

            builder.HasIndex(x => x.Slug)
                .IsUnique()
                .HasFilter("\"IsDeleted\" = false");

            builder.HasIndex(x => x.DisplayOrder);

            builder.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone");

            builder.Property(x => x.UpdatedAt).HasColumnType("timestamp with time zone");
        }
    }
}
