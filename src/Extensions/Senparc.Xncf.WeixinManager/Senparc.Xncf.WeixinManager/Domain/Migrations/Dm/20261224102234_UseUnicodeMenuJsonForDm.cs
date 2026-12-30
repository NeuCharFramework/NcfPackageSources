using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.Dm
{
    /// <inheritdoc />
    public partial class UseUnicodeMenuJsonForDm : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "MenuJson",
                table: "WeixinManager_WeixinMenuVersion",
                type: "NCLOB(32767)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "TEXT");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "MenuJson",
                table: "WeixinManager_WeixinMenuVersion",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "NCLOB(32767)");
        }
    }
}
