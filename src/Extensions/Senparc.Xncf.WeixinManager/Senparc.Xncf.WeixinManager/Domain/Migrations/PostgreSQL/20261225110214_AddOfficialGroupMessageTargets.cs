using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.PostgreSQL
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
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsToAll",
                table: "WeixinManager_WeixinGroupMessageTask",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "SendIgnoreReprint",
                table: "WeixinManager_WeixinGroupMessageTask",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TargetOpenIds",
                table: "WeixinManager_WeixinGroupMessageTask",
                type: "TEXT",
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
