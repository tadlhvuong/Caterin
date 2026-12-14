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
    public class ShippingRateConfiguration
    : IEntityTypeConfiguration<ShippingRate>
    {
        public void Configure(EntityTypeBuilder<ShippingRate> builder)
        {
            builder.ToTable("ShippingRates", table =>
            {
                table.HasCheckConstraint(
                    "CK_ShippingRates_WeightRange",
                    "\"FromWeightGram\" >= 0 AND \"ToWeightGram\" >= \"FromWeightGram\"");

                table.HasCheckConstraint(
                    "CK_ShippingRates_Fee",
                    "\"Fee\" >= 0");
            });

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Fee)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.ShippingMethodId)
                .IsRequired();

            builder.HasOne(x => x.ShippingMethod)
                .WithMany(x => x.ShippingRates)
                .HasForeignKey(x => x.ShippingMethodId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.ShippingZone)
                .WithMany(x => x.Rates)
                .HasForeignKey(x => x.ShippingZoneId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(x => new
            {
                x.ShippingZoneId,
                x.ShippingMethodId,
                x.FromWeightGram,
                x.ToWeightGram
            }).IsUnique();
        }
    }
}
