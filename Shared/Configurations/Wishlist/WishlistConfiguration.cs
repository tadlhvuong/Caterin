using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WishlistEntity = Shared.Data.Entities.Wishlist.Wishlist;

namespace Shared.Configurations.Wishlist
{
    public class ShippingMethodConfiguration : IEntityTypeConfiguration<WishlistEntity>
    {
        public void Configure(EntityTypeBuilder<WishlistEntity> builder)
        {
            builder.ToTable("wishlists");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(450);

            builder.Property(x => x.CreatedAt)
                .IsRequired().HasColumnType("timestamp with time zone");

            builder.Property(x => x.UpdatedAt)
                .IsRequired().HasColumnType("timestamp with time zone");

            // Mỗi User chỉ có một Wishlist.
            builder.HasIndex(x => x.UserId)
                .IsUnique().HasDatabaseName("IX_wishlists_UserId");

            // Wishlist - User: One-to-One.
            builder.HasOne(x => x.User)
                .WithOne(x => x.Wishlist)
                .HasForeignKey<WishlistEntity>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
