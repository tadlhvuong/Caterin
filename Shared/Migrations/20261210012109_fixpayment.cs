using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shared.Migrations
{
    /// <inheritdoc />
    public partial class fixpayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_payments_Orders_OrderId1",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "IX_payments_OrderId1",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "OrderId1",
                table: "payments");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OrderId1",
                table: "payments",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_payments_OrderId1",
                table: "payments",
                column: "OrderId1");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_Orders_OrderId1",
                table: "payments",
                column: "OrderId1",
                principalTable: "Orders",
                principalColumn: "Id");
        }
    }
}
