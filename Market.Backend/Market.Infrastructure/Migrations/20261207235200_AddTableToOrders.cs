using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Market.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTableToOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "MarketUserId",
                table: "Orders",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "CafeTableId",
                table: "Orders",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CafeTableId",
                table: "Orders",
                column: "CafeTableId");

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_CafeTables_CafeTableId",
                table: "Orders",
                column: "CafeTableId",
                principalTable: "CafeTables",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Orders_CafeTables_CafeTableId",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_CafeTableId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CafeTableId",
                table: "Orders");

            migrationBuilder.AlterColumn<int>(
                name: "MarketUserId",
                table: "Orders",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
