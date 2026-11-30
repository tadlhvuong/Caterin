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
    public sealed class CouponCategoryConfiguration
    : IEntityTypeConfiguration<CouponCategory>
    {
        public void Configure(EntityTypeBuilder<CouponCategory> builder)
        {
            builder.ToTable("coupon_categories");

            builder.HasKey(x => new
            {
                x.CouponId,
                x.CategoryId
            });

            builder.HasOne(x => x.Coupon)
                .WithMany(x => x.CouponCategories)
                .HasForeignKey(x => x.CouponId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Category)
                .WithMany(x => x.CouponCategories)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.CategoryId);
        }
    }
}
