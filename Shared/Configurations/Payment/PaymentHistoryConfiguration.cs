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
    public class PaymentHistoryConfiguration : IEntityTypeConfiguration<PaymentHistory>
    {
        public void Configure(EntityTypeBuilder<PaymentHistory> builder)
        {
            builder.ToTable("payment_histories");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.OldStatus).HasConversion<int>();

            builder.Property(x => x.NewStatus)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(x => x.Note)
                .HasMaxLength(1000);

            builder.Property(x => x.CreatedBy)
                .HasMaxLength(450);

            builder.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone")
                .IsRequired();

            builder.HasOne(x => x.Order)
                .WithMany(x => x.PaymentHistories)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.CreatedBy)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasIndex(x => x.OrderId);

            builder.HasIndex(x => x.CreatedAt);
        }
    }
}
