using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BizOptimizer.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "products",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "products",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "expenses",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "expenses",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_products_IsDeleted",
                table: "products",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_expenses_IsDeleted",
                table: "expenses",
                column: "IsDeleted");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_products_IsDeleted",
                table: "products");

            migrationBuilder.DropIndex(
                name: "IX_expenses_IsDeleted",
                table: "expenses");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "products");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "products");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "expenses");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "expenses");
        }
    }
}
