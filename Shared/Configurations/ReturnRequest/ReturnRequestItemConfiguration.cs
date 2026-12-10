using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Data.Entities.ReturnRequest;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Configurations.ReturnRequest
{
    public class ReturnRequestItemConfiguration : IEntityTypeConfiguration<ReturnRequestItem>
    {
        public void Configure(EntityTypeBuilder<ReturnRequestItem> builder)
        {
            builder.ToTable("return_request_items");

            // Primary key
            builder.HasKey(x => x.Id);

            // Properties
            builder.Property(x => x.ProductName)
                .IsRequired()
                .HasMaxLength(250);

            builder.Property(x => x.VariantName)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(x => x.UnitPrice)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.PurchasedQuantity)
                .IsRequired();

            builder.Property(x => x.ReturnQuantity)
                .IsRequired();

            // Indexes
            builder.HasIndex(x => x.ReturnRequestId)
                .HasDatabaseName("IX_ReturnRequestItems_ReturnRequestId");

            builder.HasIndex(x => x.OrderItemId)
                .HasDatabaseName("IX_ReturnRequestItems_OrderItemId");

            // Mỗi OrderItem chỉ xuất hiện một lần trong cùng một yêu cầu.
            builder.HasIndex(x => new
            {
                x.ReturnRequestId,
                x.OrderItemId
            })
            .IsUnique()
            .HasDatabaseName("IX_ReturnRequestItems_ReturnRequestId_OrderItemId");

            // Relationship: ReturnRequestItem - OrderItem
            builder.HasOne(x => x.OrderItem)
                .WithMany()
                .HasForeignKey(x => x.OrderItemId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relationship: ReturnRequestItem - ReturnRequest
            builder.HasOne(x => x.ReturnRequest)
                .WithMany(x => x.Items)
                .HasForeignKey(x => x.ReturnRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            // Check constraints
            builder.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_ReturnRequestItems_PurchasedQuantity",
                    "\"PurchasedQuantity\" > 0");

                table.HasCheckConstraint(
                    "CK_ReturnRequestItems_ReturnQuantity",
                    "\"ReturnQuantity\" > 0 AND \"ReturnQuantity\" <= \"PurchasedQuantity\"");

                table.HasCheckConstraint(
                    "CK_ReturnRequestItems_UnitPrice",
                    "\"UnitPrice\" >= 0");
            });
        }
    }
}
