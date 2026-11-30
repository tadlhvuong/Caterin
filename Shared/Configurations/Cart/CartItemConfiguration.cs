using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Data.Entities.Cart;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Configurations.Cart
{
    public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
    {
        public void Configure(EntityTypeBuilder<CartItem> builder)
        {
            builder.ToTable("cart_items", table =>
            {
                table.HasCheckConstraint(
                    "CK_cart_items_Quantity",
                    "\"Quantity\" > 0");
            });

            builder.HasKey(x => x.Id);

            builder.Property(x => x.CartId)
                .IsRequired();

            builder.Property(x => x.ProductVariantId)
                .IsRequired();

            builder.Property(x => x.Quantity)
                .IsRequired();

            builder.Property(x => x.CreatedAt)
                .IsRequired();

            // CartItem thuộc một Cart
            builder.HasOne(x => x.Cart)
                .WithMany(x => x.CartItems)
                .HasForeignKey(x => x.CartId)
                .OnDelete(DeleteBehavior.Cascade);

            // CartItem tham chiếu một ProductVariant
            builder.HasOne(x => x.ProductVariant)
                .WithMany(x => x.CartItems)
                .HasForeignKey(x => x.ProductVariantId)
                .OnDelete(DeleteBehavior.Restrict);

            // Không cho phép trùng biến thể trong cùng giỏ hàng
            builder.HasIndex(x => new
            {
                x.CartId,
                x.ProductVariantId
            }).IsUnique();
        }
    }
}
