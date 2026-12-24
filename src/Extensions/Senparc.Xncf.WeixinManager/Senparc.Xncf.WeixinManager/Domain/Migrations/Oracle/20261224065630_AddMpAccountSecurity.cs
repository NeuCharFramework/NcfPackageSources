using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.Oracle
{
    public partial class AddMpAccountSecurity : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>("AppSecretProtected", "WeixinManager_MpAccount", type: "NVARCHAR2(4000)", maxLength: 4000, nullable: true);
            migrationBuilder.AddColumn<bool>("Enabled", "WeixinManager_MpAccount", type: "NUMBER(1)", nullable: false, defaultValue: true);
            migrationBuilder.AddColumn<string>("EncodingAESKeyProtected", "WeixinManager_MpAccount", type: "NVARCHAR2(4000)", maxLength: 4000, nullable: true);
            migrationBuilder.AddColumn<DateTime>("LastConnectionCheckTime", "WeixinManager_MpAccount", type: "TIMESTAMP(7)", nullable: true);
            migrationBuilder.AddColumn<string>("LastConnectionErrorCode", "WeixinManager_MpAccount", type: "NVARCHAR2(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<bool>("LastConnectionSuccess", "WeixinManager_MpAccount", type: "NUMBER(1)", nullable: true);
            migrationBuilder.AddColumn<string>("TokenProtected", "WeixinManager_MpAccount", type: "NVARCHAR2(4000)", maxLength: 4000, nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn("AppSecretProtected", "WeixinManager_MpAccount");
            migrationBuilder.DropColumn("Enabled", "WeixinManager_MpAccount");
            migrationBuilder.DropColumn("EncodingAESKeyProtected", "WeixinManager_MpAccount");
            migrationBuilder.DropColumn("LastConnectionCheckTime", "WeixinManager_MpAccount");
            migrationBuilder.DropColumn("LastConnectionErrorCode", "WeixinManager_MpAccount");
            migrationBuilder.DropColumn("LastConnectionSuccess", "WeixinManager_MpAccount");
            migrationBuilder.DropColumn("TokenProtected", "WeixinManager_MpAccount");
        }
    }
}
