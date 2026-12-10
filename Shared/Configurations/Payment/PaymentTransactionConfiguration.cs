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
    public class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
    {
        public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
        {
            builder.ToTable("payment_transactions");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.TransactionId)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(x => x.Gateway)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.RawResponse)
                .HasColumnType("text");

            builder.Property(x => x.IsSuccess)
                .IsRequired();

            builder.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone")
                .IsRequired();

            builder.HasOne(x => x.Payment)
                .WithMany(x => x.Transactions)
                .HasForeignKey(x => x.PaymentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(x => new
            {
                x.Gateway,
                x.TransactionId
            })
            .IsUnique();

            builder.HasIndex(x => x.PaymentId);
        }
    }
}
