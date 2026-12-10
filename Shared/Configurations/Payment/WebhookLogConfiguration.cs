using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Data.Entities.Payment;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Configurations.Wishlist
{
    public class WebhookLogConfiguration : IEntityTypeConfiguration<WebhookLog>
    {
        public void Configure(EntityTypeBuilder<WebhookLog> builder)
        {
            builder.ToTable("webhook_logs");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Provider)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.EventId)
                .HasMaxLength(150);

            builder.Property(x => x.EventType)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(x => x.Payload)
                .HasColumnType("text")
                .IsRequired();

            builder.Property(x => x.ErrorMessage)
                .HasMaxLength(1000);

            builder.Property(x => x.IsProcessed)
                .IsRequired();

            builder.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone")
                .IsRequired();
            builder.Property(x => x.ProcessedAt).HasColumnType("timestamp with time zone");

            builder.HasIndex(x => new
            {
                x.Provider,
                x.EventId
            })
            .IsUnique()
            .HasFilter("\"EventId\" IS NOT NULL");

            builder.HasIndex(x => x.IsProcessed);

            builder.HasIndex(x => x.CreatedAt);
        }
    }
}
