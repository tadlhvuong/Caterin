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
    public class FlashSaleItemConfiguration
    : IEntityTypeConfiguration<FlashSaleItem>
    {
        public void Configure(EntityTypeBuilder<FlashSaleItem> builder)
        {
            builder.ToTable("flash_sale_items", table =>
            {
                table.HasCheckConstraint(
                    "CK_flash_sale_items_SalePrice",
                    "\"SalePrice\" > 0");

                table.HasCheckConstraint(
                    "CK_flash_sale_items_QuantityLimit",
                    "\"QuantityLimit\" > 0");

                table.HasCheckConstraint(
                    "CK_flash_sale_items_SoldQuantity",
                    "\"SoldQuantity\" >= 0");

                table.HasCheckConstraint(
                    "CK_flash_sale_items_ReservedQuantity",
                    "\"ReservedQuantity\" >= 0");

                table.HasCheckConstraint(
                    "CK_flash_sale_items_QuantityAvailable",
                    "\"SoldQuantity\" + \"ReservedQuantity\" <= \"QuantityLimit\"");
            });
            builder.HasKey(x => x.Id);

            builder.Property(x => x.SalePrice)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.QuantityLimit)
                .IsRequired();

            builder.Property(x => x.SoldQuantity)
                .HasDefaultValue(0);

            builder.Property(x => x.ReservedQuantity)
                .HasDefaultValue(0);

            builder.Property(x => x.CreatedAt)
                .IsRequired().HasColumnType("timestamp with time zone");

            builder.Property(x => x.IsActive)
    .IsRequired()
    .HasDefaultValue(false);
            // Không cho một Variant xuất hiện hai lần
            // trong cùng một Flash Sale.
            builder.HasIndex(x => new
            {
                x.EventId,
                x.ProductVariantId
            })
            .IsUnique();

            builder.HasIndex(x => x.ProductVariantId);
            builder.HasOne(x => x.FlashSale)
    .WithMany(x => x.Items)
    .HasForeignKey(x => x.EventId)
    .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.ProductVariant)
                .WithMany()
                .HasForeignKey(x => x.ProductVariantId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
