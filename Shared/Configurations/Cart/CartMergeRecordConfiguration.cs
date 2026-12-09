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
    public class CartMergeRecordConfiguration
    : IEntityTypeConfiguration<CartMergeRecord>
    {
        public void Configure(
            EntityTypeBuilder<CartMergeRecord> builder)
        {
            builder.ToTable("cart_merge_records");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(450);

            builder.Property(x => x.MergeId)
                .IsRequired();

            builder.Property(x => x.CreatedAt)
                .IsRequired().HasColumnType("timestamp with time zone");

            builder.HasIndex(x => new
            {
                x.UserId,
                x.MergeId
            })
            .IsUnique();

            builder.HasIndex(x => new { x.UserId, x.MergeId })
    .IsUnique()
    .HasDatabaseName("ux_cart_merge_records_user_merge");
        }
    }
}
