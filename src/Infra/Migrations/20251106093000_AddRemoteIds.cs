using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BizOptimizer.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddRemoteIds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RemoteId",
                table: "products",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RemoteId",
                table: "expenses",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_products_RemoteId",
                table: "products",
                column: "RemoteId");

            migrationBuilder.CreateIndex(
                name: "IX_expenses_RemoteId",
                table: "expenses",
                column: "RemoteId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_products_RemoteId",
                table: "products");

            migrationBuilder.DropIndex(
                name: "IX_expenses_RemoteId",
                table: "expenses");

            migrationBuilder.DropColumn(
                name: "RemoteId",
                table: "products");

            migrationBuilder.DropColumn(
                name: "RemoteId",
                table: "expenses");
        }
    }
}
