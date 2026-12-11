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
    public class ShippingAddressConfiguration : IEntityTypeConfiguration<ShippingAddress>
    {
        public void Configure(EntityTypeBuilder<ShippingAddress> builder)
        {
            builder.ToTable("shipping_addresses");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(450);

            builder.Property(x => x.RecipientName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.Phone)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(x => x.Province)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.Ward)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.AddressLine)
                .IsRequired()
                .HasMaxLength(255);

            builder.Property(x => x.IsDefault)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(x => x.CreatedAt)
                .IsRequired();

            builder.Property(x => x.UpdatedAt)
                .IsRequired();

            // Một user chỉ có tối đa một địa chỉ mặc định.
            builder.HasIndex(x => x.UserId)
                .HasDatabaseName("IX_customer_addresses_UserId");

            builder.HasIndex(x => x.UserId)
                .IsUnique()
                .HasFilter("\"IsDefault\" = TRUE")
                .HasDatabaseName("UX_customer_addresses_UserId_Default");

            // Relationship
            builder.HasOne(x => x.User)
                .WithMany(x => x.ShippingAddresses)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
