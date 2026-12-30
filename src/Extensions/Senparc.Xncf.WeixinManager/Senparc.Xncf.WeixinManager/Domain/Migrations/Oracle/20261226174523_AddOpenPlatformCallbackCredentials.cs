using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.Oracle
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
                type: "NCLOB",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ComponentVerifyTicketReceivedAt",
                table: "WeixinManager_WeixinPlatformAccount",
                type: "TIMESTAMP(7)",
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
