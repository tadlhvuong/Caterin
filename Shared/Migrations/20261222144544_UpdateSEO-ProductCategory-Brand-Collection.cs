using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shared.Migrations
{
    /// <inheritdoc />
    public partial class UpdateSEOProductCategoryBrandCollection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<bool>(
                name: "NoIndex",
                table: "ProductCategories",
                type: "boolean",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AddColumn<string>(
                name: "CanonicalUrl",
                table: "ProductCategories",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "NoIndex",
                table: "Collections",
                type: "boolean",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AddColumn<string>(
                name: "CanonicalUrl",
                table: "Collections",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "NoIndex",
                table: "Brands",
                type: "boolean",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AddColumn<string>(
                name: "CanonicalUrl",
                table: "Brands",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Collections_DisplayOrder",
                table: "Collections",
                column: "DisplayOrder");

            migrationBuilder.CreateIndex(
                name: "IX_Brands_DisplayOrder",
                table: "Brands",
                column: "DisplayOrder");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Collections_DisplayOrder",
                table: "Collections");

            migrationBuilder.DropIndex(
                name: "IX_Brands_DisplayOrder",
                table: "Brands");

            migrationBuilder.DropColumn(
                name: "CanonicalUrl",
                table: "ProductCategories");

            migrationBuilder.DropColumn(
                name: "CanonicalUrl",
                table: "Collections");

            migrationBuilder.DropColumn(
                name: "CanonicalUrl",
                table: "Brands");

            migrationBuilder.AlterColumn<bool>(
                name: "NoIndex",
                table: "ProductCategories",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldDefaultValue: false);

            migrationBuilder.AlterColumn<bool>(
                name: "NoIndex",
                table: "Collections",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldDefaultValue: false);

            migrationBuilder.AlterColumn<bool>(
                name: "NoIndex",
                table: "Brands",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldDefaultValue: false);
        }
    }
}
