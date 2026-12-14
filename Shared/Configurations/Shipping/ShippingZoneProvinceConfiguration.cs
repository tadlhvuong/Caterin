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
    public class ShippingZoneProvinceConfiguration
    : IEntityTypeConfiguration<ShippingZoneProvince>
    {
        public void Configure(EntityTypeBuilder<ShippingZoneProvince> builder)
        {
            builder.ToTable("ShippingZoneProvinces");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.ProvinceCode)
                .HasMaxLength(20)
                .IsRequired();

            builder.HasIndex(x => x.ProvinceCode)
                .IsUnique();

            builder.HasOne(x => x.ShippingZone)
                .WithMany(x => x.Provinces)
                .HasForeignKey(x => x.ShippingZoneId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
