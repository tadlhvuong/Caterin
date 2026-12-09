using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Shared.Migrations
{
    /// <inheritdoc />
    public partial class AddFlashSaleTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "flash_sales",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    StartAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_flash_sales", x => x.Id);
                    table.CheckConstraint("CK_flash_sales_DateRange", "\"EndAt\" > \"StartAt\"");
                });

            migrationBuilder.CreateTable(
                name: "flash_sale_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EventId = table.Column<int>(type: "integer", nullable: false),
                    ProductVariantId = table.Column<int>(type: "integer", nullable: false),
                    SalePrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    QuantityLimit = table.Column<int>(type: "integer", nullable: false),
                    SoldQuantity = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    ReservedQuantity = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_flash_sale_items", x => x.Id);
                    table.CheckConstraint("CK_flash_sale_items_QuantityAvailable", "\"SoldQuantity\" + \"ReservedQuantity\" <= \"QuantityLimit\"");
                    table.CheckConstraint("CK_flash_sale_items_QuantityLimit", "\"QuantityLimit\" > 0");
                    table.CheckConstraint("CK_flash_sale_items_ReservedQuantity", "\"ReservedQuantity\" >= 0");
                    table.CheckConstraint("CK_flash_sale_items_SalePrice", "\"SalePrice\" > 0");
                    table.CheckConstraint("CK_flash_sale_items_SoldQuantity", "\"SoldQuantity\" >= 0");
                    table.ForeignKey(
                        name: "FK_flash_sale_items_ProductVariants_ProductVariantId",
                        column: x => x.ProductVariantId,
                        principalTable: "ProductVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_flash_sale_items_flash_sales_EventId",
                        column: x => x.EventId,
                        principalTable: "flash_sales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_flash_sale_items_EventId_ProductVariantId",
                table: "flash_sale_items",
                columns: new[] { "EventId", "ProductVariantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_flash_sale_items_ProductVariantId",
                table: "flash_sale_items",
                column: "ProductVariantId");

            migrationBuilder.CreateIndex(
                name: "IX_flash_sales_IsDeleted_IsPublished_StartAt_EndAt",
                table: "flash_sales",
                columns: new[] { "IsDeleted", "IsPublished", "StartAt", "EndAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "flash_sale_items");

            migrationBuilder.DropTable(
                name: "flash_sales");
        }
    }
}
