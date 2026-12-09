using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shared.Migrations
{
    /// <inheritdoc />
    public partial class LinkFlashSaleFlashSaleTimeSlot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TimeSlotId",
                table: "flash_sales",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_flash_sales_TimeSlotId",
                table: "flash_sales",
                column: "TimeSlotId");

            migrationBuilder.AddForeignKey(
                name: "FK_flash_sales_flash_sale_time_slots_TimeSlotId",
                table: "flash_sales",
                column: "TimeSlotId",
                principalTable: "flash_sale_time_slots",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_flash_sales_flash_sale_time_slots_TimeSlotId",
                table: "flash_sales");

            migrationBuilder.DropIndex(
                name: "IX_flash_sales_TimeSlotId",
                table: "flash_sales");

            migrationBuilder.DropColumn(
                name: "TimeSlotId",
                table: "flash_sales");
        }
    }
}
