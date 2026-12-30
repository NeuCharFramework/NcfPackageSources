using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class AddWeixinAuditLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinAuditLog",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    AccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    PlatformType = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    OperatorName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Action = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Success = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Detail = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ErrorCode = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinAuditLog", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinAuditLog_AccountId_AddTime",
                table: "WeixinManager_WeixinAuditLog",
                columns: new[] { "AccountId", "AddTime" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinAuditLog_Action",
                table: "WeixinManager_WeixinAuditLog",
                column: "Action");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinAuditLog");
        }
    }
}
