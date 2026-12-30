using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class AddOpenPlatformCallbackCredentials : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ComponentVerifyTicketProtected",
                table: "WeixinManager_WeixinPlatformAccount",
                type: "TEXT",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ComponentVerifyTicketReceivedAt",
                table: "WeixinManager_WeixinPlatformAccount",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ComponentVerifyTicketProtected",
                table: "WeixinManager_WeixinPlatformAccount");

            migrationBuilder.DropColumn(
                name: "ComponentVerifyTicketReceivedAt",
                table: "WeixinManager_WeixinPlatformAccount");
        }
    }
}
