using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Data.Entities.ReturnRequest;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ReturnRequestEntity = Shared.Data.Entities.ReturnRequest.ReturnRequest;

namespace Shared.Configurations.ReturnRequest
{
    public class ReturnRequestConfiguration : IEntityTypeConfiguration<ReturnRequestEntity>
    {
        public void Configure(EntityTypeBuilder<ReturnRequestEntity> builder)
        {
            builder.ToTable("retturn_requests");

            // Primary key
            builder.HasKey(x => x.Id);

            // Properties
            builder.Property(x => x.RequestCode)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(450);

            builder.Property(x => x.RequestType)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(x => x.Reason)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(x => x.Description)
                .HasMaxLength(1000);

            builder.Property(x => x.Status)
                .IsRequired()
                .HasMaxLength(30)
                .HasDefaultValue("Pending");

            builder.Property(x => x.RequestedAt)
                .IsRequired()
                .HasColumnType("timestamp with time zone");

            builder.Property(x => x.ProcessedAt)
                .HasColumnType("timestamp with time zone");

            builder.Property(x => x.AdminNote)
                .HasMaxLength(1000);

            // Unique indexes
            builder.HasIndex(x => x.RequestCode)
                .IsUnique()
                .HasDatabaseName("IX_ReturnRequests_RequestCode");

            // Mỗi đơn hàng chỉ có một yêu cầu đổi trả.
            builder.HasIndex(x => x.OrderId)
                .IsUnique()
                .HasDatabaseName("IX_ReturnRequests_OrderId");

            // Index phục vụ truy vấn yêu cầu theo khách hàng.
            builder.HasIndex(x => new
            {
                x.UserId,
                x.RequestedAt
            })
            .HasDatabaseName("IX_ReturnRequests_UserId_RequestedAt");

            // Index phục vụ lọc trạng thái trong Admin.
            builder.HasIndex(x => new
            {
                x.Status,
                x.RequestedAt
            })
            .HasDatabaseName("IX_ReturnRequests_Status_RequestedAt");

            // Relationship: ReturnRequest - Order
            builder.HasOne(x => x.Order)
                .WithMany()
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relationship: ReturnRequest - ReturnRequestItem
            builder.HasMany(x => x.Items)
                .WithOne(x => x.ReturnRequest)
                .HasForeignKey(x => x.ReturnRequestId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
