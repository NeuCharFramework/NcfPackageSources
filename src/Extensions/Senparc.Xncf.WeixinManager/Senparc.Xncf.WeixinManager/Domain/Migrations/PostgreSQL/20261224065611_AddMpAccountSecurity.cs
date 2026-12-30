using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.PostgreSQL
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
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Enabled",
                table: "WeixinManager_MpAccount",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "EncodingAESKeyProtected",
                table: "WeixinManager_MpAccount",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastConnectionCheckTime",
                table: "WeixinManager_MpAccount",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastConnectionErrorCode",
                table: "WeixinManager_MpAccount",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LastConnectionSuccess",
                table: "WeixinManager_MpAccount",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TokenProtected",
                table: "WeixinManager_MpAccount",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);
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
