using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shared.Migrations
{
    /// <inheritdoc />
    public partial class AddFlashSaleIdToOrderItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FlashSaleId",
                table: "OrderItems",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_FlashSaleId",
                table: "OrderItems",
                column: "FlashSaleId");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderItems_flash_sales_FlashSaleId",
                table: "OrderItems",
                column: "FlashSaleId",
                principalTable: "flash_sales",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderItems_flash_sales_FlashSaleId",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "IX_OrderItems_FlashSaleId",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "FlashSaleId",
                table: "OrderItems");
        }
    }
}
