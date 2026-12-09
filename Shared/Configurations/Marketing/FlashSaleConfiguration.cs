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
    public class FlashSaleConfiguration : IEntityTypeConfiguration<FlashSale>
    {
        public void Configure(EntityTypeBuilder<FlashSale> builder)
        {
            builder.ToTable("flash_sales", table =>
            {
                table.HasCheckConstraint(
                    "CK_flash_sales_DateRange",
                    "\"EndAt\" > \"StartAt\"");
            });

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(255);

            builder.Property(x => x.Description)
                .HasColumnType("text");

            builder.Property(x => x.StartAt)
                .IsRequired().HasColumnType("timestamp without time zone");

            builder.Property(x => x.EndAt)
                .IsRequired().HasColumnType("timestamp without time zone");

            builder.Property(x => x.IsPublished)
                .HasDefaultValue(false);

            builder.Property(x => x.IsDeleted)
                .HasDefaultValue(false);

            builder.Property(x => x.CreatedAt)
                .IsRequired().HasColumnType("timestamp with time zone");

            builder.Property(x => x.UpdatedAt).HasColumnType("timestamp with time zone");

            builder.HasOne(x => x.TimeSlot)
                .WithMany()
                .HasForeignKey(x => x.TimeSlotId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.TimeSlotId);

            builder.HasIndex(x => new
            {
                x.IsDeleted,
                x.IsPublished,
                x.StartAt,
                x.EndAt
            });

            builder.HasMany(x => x.Items)
                .WithOne(x => x.FlashSale)
                .HasForeignKey(x => x.EventId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
