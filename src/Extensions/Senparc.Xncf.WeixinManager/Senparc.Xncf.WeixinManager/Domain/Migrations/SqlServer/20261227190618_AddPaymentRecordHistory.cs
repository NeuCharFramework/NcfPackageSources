using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class AddPaymentRecordHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinPaymentRecord",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountId = table.Column<int>(type: "int", nullable: false),
                    MerchantId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SubMerchantId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Operation = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    TransactionId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    OutTradeNo = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    OutRefundNo = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    RefundId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    State = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    TotalFee = table.Column<int>(type: "int", nullable: true),
                    RefundFee = table.Column<int>(type: "int", nullable: true),
                    Currency = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: true),
                    Flag = table.Column<bool>(type: "bit", nullable: false),
                    AddTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AdminRemark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinPaymentRecord", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinPaymentRecord_AccountId_MerchantId_Id",
                table: "WeixinManager_WeixinPaymentRecord",
                columns: new[] { "AccountId", "MerchantId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinPaymentRecord_AccountId_OutRefundNo",
                table: "WeixinManager_WeixinPaymentRecord",
                columns: new[] { "AccountId", "OutRefundNo" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinPaymentRecord_AccountId_OutTradeNo",
                table: "WeixinManager_WeixinPaymentRecord",
                columns: new[] { "AccountId", "OutTradeNo" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinPaymentRecord");
        }
    }
}
