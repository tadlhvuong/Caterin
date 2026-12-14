using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shared.Migrations
{
    /// <inheritdoc />
    public partial class SyncShippingRateShippingMethod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShippingRates_ShippingZoneId_FromWeightGram_ToWeightGram",
                table: "ShippingRates");

            migrationBuilder.AddColumn<int>(
                name: "ShippingMethodId",
                table: "ShippingRates",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_ShippingRates_ShippingMethodId",
                table: "ShippingRates",
                column: "ShippingMethodId");

            migrationBuilder.CreateIndex(
                name: "IX_ShippingRates_ShippingZoneId_ShippingMethodId_FromWeightGra~",
                table: "ShippingRates",
                columns: new[] { "ShippingZoneId", "ShippingMethodId", "FromWeightGram", "ToWeightGram" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ShippingRates_shipping_methods_ShippingMethodId",
                table: "ShippingRates",
                column: "ShippingMethodId",
                principalTable: "shipping_methods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ShippingRates_shipping_methods_ShippingMethodId",
                table: "ShippingRates");

            migrationBuilder.DropIndex(
                name: "IX_ShippingRates_ShippingMethodId",
                table: "ShippingRates");

            migrationBuilder.DropIndex(
                name: "IX_ShippingRates_ShippingZoneId_ShippingMethodId_FromWeightGra~",
                table: "ShippingRates");

            migrationBuilder.DropColumn(
                name: "ShippingMethodId",
                table: "ShippingRates");

            migrationBuilder.CreateIndex(
                name: "IX_ShippingRates_ShippingZoneId_FromWeightGram_ToWeightGram",
                table: "ShippingRates",
                columns: new[] { "ShippingZoneId", "FromWeightGram", "ToWeightGram" },
                unique: true);
        }
    }
}
