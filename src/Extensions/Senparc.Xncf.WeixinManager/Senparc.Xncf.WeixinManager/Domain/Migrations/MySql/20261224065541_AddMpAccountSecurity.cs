using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.MySql
{
    /// <inheritdoc />
    public partial class AddMpAccountSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AppSecretProtected",
                table: "WeixinManager_MpAccount",
                type: "varchar(4000)",
                maxLength: 4000,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<bool>(
                name: "Enabled",
                table: "WeixinManager_MpAccount",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "EncodingAESKeyProtected",
                table: "WeixinManager_MpAccount",
                type: "varchar(4000)",
                maxLength: 4000,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<DateTime>(
                name: "LastConnectionCheckTime",
                table: "WeixinManager_MpAccount",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastConnectionErrorCode",
                table: "WeixinManager_MpAccount",
                type: "varchar(100)",
                maxLength: 100,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<bool>(
                name: "LastConnectionSuccess",
                table: "WeixinManager_MpAccount",
                type: "tinyint(1)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TokenProtected",
                table: "WeixinManager_MpAccount",
                type: "varchar(4000)",
                maxLength: 4000,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AppSecretProtected",
                table: "WeixinManager_MpAccount");

            migrationBuilder.DropColumn(
                name: "Enabled",
                table: "WeixinManager_MpAccount");

            migrationBuilder.DropColumn(
                name: "EncodingAESKeyProtected",
                table: "WeixinManager_MpAccount");

            migrationBuilder.DropColumn(
                name: "LastConnectionCheckTime",
                table: "WeixinManager_MpAccount");

            migrationBuilder.DropColumn(
                name: "LastConnectionErrorCode",
                table: "WeixinManager_MpAccount");

            migrationBuilder.DropColumn(
                name: "LastConnectionSuccess",
                table: "WeixinManager_MpAccount");

            migrationBuilder.DropColumn(
                name: "TokenProtected",
                table: "WeixinManager_MpAccount");
        }
    }
}
