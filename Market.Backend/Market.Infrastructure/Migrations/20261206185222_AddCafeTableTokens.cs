using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Market.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCafeTableTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TableToken",
                table: "CafeTables",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE [CafeTables]
                SET [TableToken] = CONVERT(nvarchar(64), CRYPT_GEN_RANDOM(32), 2)
                WHERE [TableToken] IS NULL;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "TableToken",
                table: "CafeTables",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CafeTables_TableToken",
                table: "CafeTables",
                column: "TableToken",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CafeTables_TableToken",
                table: "CafeTables");

            migrationBuilder.DropColumn(
                name: "TableToken",
                table: "CafeTables");
        }
    }
}
