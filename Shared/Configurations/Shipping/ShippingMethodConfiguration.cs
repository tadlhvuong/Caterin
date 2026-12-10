using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Data.Entities.Shipping;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Configurations.Shipping
{
    public class ShippingMethodConfiguration : IEntityTypeConfiguration<ShippingMethod>
    {
        public void Configure(EntityTypeBuilder<ShippingMethod> builder)
        {
            builder.ToTable("shipping_methods");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Code)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasIndex(x => x.Code)
                .IsUnique();

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(x => x.Description)
                .HasMaxLength(500);

            builder.Property(x => x.ShippingFee)
                .HasPrecision(18, 2)
                .HasDefaultValue(0);

            builder.Property(x => x.EstimatedMinDays)
                .IsRequired();

            builder.Property(x => x.EstimatedMaxDays)
                .IsRequired();

            builder.Property(x => x.IsActive)
                .HasDefaultValue(true);

            builder.Property(x => x.DisplayOrder)
                .HasDefaultValue(0);

            builder.Property(x => x.CreatedAt).IsRequired().HasColumnType("timestamp with time zone");

            builder.HasCheckConstraint(
                "CK_shipping_methods_shipping_fee",
                "\"ShippingFee\" >= 0");

            builder.HasCheckConstraint(
                "CK_shipping_methods_estimated_days",
                "\"EstimatedMinDays\" >= 0 AND \"EstimatedMaxDays\" >= \"EstimatedMinDays\"");
        }
    }
}
