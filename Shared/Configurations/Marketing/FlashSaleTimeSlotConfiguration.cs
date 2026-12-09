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
    public class FlashSaleTimeSlotConfiguration : IEntityTypeConfiguration<FlashSaleTimeSlot>
    {
        public void Configure(EntityTypeBuilder<FlashSaleTimeSlot> builder)
        {
            builder.ToTable("flash_sale_time_slots", table =>
            {
                table.HasCheckConstraint(
                    "CK_flash_sale_time_slots_ValidTime",
                    "\"EndTime\" > \"StartTime\"");
            });

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name)
                .HasMaxLength(100)
                .IsRequired();

            builder.Property(x => x.StartTime)
                .IsRequired();

            builder.Property(x => x.EndTime)
                .IsRequired();

            builder.Property(x => x.DisplayOrder)
                .IsRequired();

            builder.Property(x => x.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            builder.Property(x => x.CreatedAt)
                .IsRequired().HasColumnType("timestamp with time zone");

            builder.HasIndex(x => x.DisplayOrder);
        }
    }
}
