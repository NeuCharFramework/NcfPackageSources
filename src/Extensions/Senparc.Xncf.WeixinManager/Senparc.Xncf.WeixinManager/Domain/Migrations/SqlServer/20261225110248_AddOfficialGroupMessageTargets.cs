using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class AddOfficialGroupMessageTargets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClientMessageId",
                table: "WeixinManager_WeixinGroupMessageTask",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsToAll",
                table: "WeixinManager_WeixinGroupMessageTask",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "SendIgnoreReprint",
                table: "WeixinManager_WeixinGroupMessageTask",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TargetOpenIds",
                table: "WeixinManager_WeixinGroupMessageTask",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClientMessageId",
                table: "WeixinManager_WeixinGroupMessageTask");

            migrationBuilder.DropColumn(
                name: "IsToAll",
                table: "WeixinManager_WeixinGroupMessageTask");

            migrationBuilder.DropColumn(
                name: "SendIgnoreReprint",
                table: "WeixinManager_WeixinGroupMessageTask");

            migrationBuilder.DropColumn(
                name: "TargetOpenIds",
                table: "WeixinManager_WeixinGroupMessageTask");
        }
    }
}
