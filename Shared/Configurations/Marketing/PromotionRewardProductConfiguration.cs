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
    public sealed class PromotionRewardProductConfiguration
     : IEntityTypeConfiguration<PromotionRewardProduct>
    {
        public void Configure(EntityTypeBuilder<PromotionRewardProduct> builder)
        {
            builder.ToTable("promotion_reward_products");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Quantity)
                .IsRequired();

            builder.HasOne(x => x.Promotion)
                .WithMany(x => x.PromotionRewardProducts)
                .HasForeignKey(x => x.PromotionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Product)
                .WithMany()
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => new
            {
                x.PromotionId,
                x.ProductId
            })
            .IsUnique();
        }
    }
}
