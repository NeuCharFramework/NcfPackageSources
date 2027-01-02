using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.PostgreSQL
{
    /// <inheritdoc />
    public partial class AddWeixinUserBlacklist : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WeixinManager_WeixinUser_MpAccountId",
                table: "WeixinManager_WeixinUser");

            migrationBuilder.AddColumn<bool>(
                name: "IsBlacklisted",
                table: "WeixinManager_WeixinUser",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinUser_MpAccountId_IsBlacklisted",
                table: "WeixinManager_WeixinUser",
                columns: new[] { "MpAccountId", "IsBlacklisted" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WeixinManager_WeixinUser_MpAccountId_IsBlacklisted",
                table: "WeixinManager_WeixinUser");

            migrationBuilder.DropColumn(
                name: "IsBlacklisted",
                table: "WeixinManager_WeixinUser");

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinUser_MpAccountId",
                table: "WeixinManager_WeixinUser",
                column: "MpAccountId");
        }
    }
}
