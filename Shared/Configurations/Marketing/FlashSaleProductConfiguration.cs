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
    public sealed class FlashSaleProductConfiguration : IEntityTypeConfiguration<FlashSaleProduct>
    {
        public void Configure(EntityTypeBuilder<FlashSaleProduct> builder)
        {
            builder.ToTable("flash_sale_products");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.OrderLimit);

            builder.Property(x => x.CreatedAt)
                .IsRequired().HasColumnType("timestamp with time zone");
            builder.HasIndex(x => new
            {
                x.EventId,
                x.ProductId
            }).IsUnique();

            builder.HasOne(x => x.FlashSale)
                .WithMany(x => x.Products)
                .HasForeignKey(x => x.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Product)
                .WithMany()
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_flash_sale_products_OrderLimit",
                    "\"OrderLimit\" > 0");
            });
        }
    }
}
