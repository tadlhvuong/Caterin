using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shared.Migrations
{
    /// <inheritdoc />
    public partial class changeNameCartErrorMergeDulipcate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "IX_cart_merge_records_UserId_MergeId",
                table: "cart_merge_records",
                newName: "ux_cart_merge_records_user_merge");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "ux_cart_merge_records_user_merge",
                table: "cart_merge_records",
                newName: "IX_cart_merge_records_UserId_MergeId");
        }
    }
}
