using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Data.Entities.Wishlist;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Configurations.Wishlist
{
    public class WishlistItemConfiguration : IEntityTypeConfiguration<WishlistItem>
    {
        public void Configure(EntityTypeBuilder<WishlistItem> builder)
        {
            builder.ToTable("wishlist_items");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.WishlistId)
                .IsRequired();

            builder.Property(x => x.ProductId)
                .IsRequired();

            builder.Property(x => x.CreatedAt)
                .IsRequired().HasColumnType("timestamp with time zone");

            // Không cho phép một sản phẩm xuất hiện hai lần
            // trong cùng một Wishlist.
            builder.HasIndex(x => new
            {
                x.WishlistId,
                x.ProductId
            }).IsUnique().HasDatabaseName("IX_wishlist_items_WishlistId_ProductId");

            // Wishlist - WishlistItem: One-to-Many.
            builder.HasOne(x => x.Wishlist)
                .WithMany(x => x.WishlistItems)
                .HasForeignKey(x => x.WishlistId)
                .OnDelete(DeleteBehavior.Cascade);

            // Product - WishlistItem: One-to-Many.
            builder.HasOne(x => x.Product)
                .WithMany()
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
