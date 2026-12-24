using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.Oracle
{
    public partial class AddOfficialAccountMenuVersions : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinMenuVersion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false).Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MpAccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    VersionNo = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MenuJson = table.Column<string>(type: "NCLOB", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    OperatorName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    PublishedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_WeixinManager_WeixinMenuVersion", x => x.Id));
            migrationBuilder.CreateIndex("IX_WeixinManager_WeixinMenuVersion_MpAccountId_VersionNo", "WeixinManager_WeixinMenuVersion", new[] { "MpAccountId", "VersionNo" }, unique: true);
            migrationBuilder.CreateIndex("IX_WeixinManager_WeixinMenuVersion_MpAccountId_Status", "WeixinManager_WeixinMenuVersion", new[] { "MpAccountId", "Status" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable("WeixinManager_WeixinMenuVersion");
        }
    }
}
