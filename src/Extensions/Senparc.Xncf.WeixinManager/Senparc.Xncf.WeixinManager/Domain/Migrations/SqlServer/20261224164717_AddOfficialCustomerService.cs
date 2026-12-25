using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class AddOfficialCustomerService : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinCustomerServiceConversation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MpAccountId = table.Column<int>(type: "int", nullable: false),
                    OpenId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AssignedAdminUserId = table.Column<int>(type: "int", nullable: true),
                    LastMessagePreview = table.Column<string>(type: "nvarchar(max)", maxLength: 1000, nullable: true),
                    UnreadCount = table.Column<int>(type: "int", nullable: false),
                    LastMessageAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Flag = table.Column<bool>(type: "bit", nullable: false),
                    AddTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AdminRemark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinCustomerServiceConversation", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinCustomerServiceMessage",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConversationId = table.Column<int>(type: "int", nullable: false),
                    MpAccountId = table.Column<int>(type: "int", nullable: false),
                    OpenId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Direction = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MessageType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", maxLength: 1000, nullable: true),
                    MediaId = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OperatorAdminUserId = table.Column<int>(type: "int", nullable: true),
                    RemoteMessageId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ErrorMessage = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    MessageAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Flag = table.Column<bool>(type: "bit", nullable: false),
                    AddTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AdminRemark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinCustomerServiceMessage", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinCustomerServiceConversation_MpAccountId_AssignedAdminUserId_Status",
                table: "WeixinManager_WeixinCustomerServiceConversation",
                columns: new[] { "MpAccountId", "AssignedAdminUserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinCustomerServiceConversation_MpAccountId_OpenId",
                table: "WeixinManager_WeixinCustomerServiceConversation",
                columns: new[] { "MpAccountId", "OpenId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinCustomerServiceConversation_MpAccountId_Status_LastMessageAt",
                table: "WeixinManager_WeixinCustomerServiceConversation",
                columns: new[] { "MpAccountId", "Status", "LastMessageAt" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinCustomerServiceMessage_ConversationId_MessageAt",
                table: "WeixinManager_WeixinCustomerServiceMessage",
                columns: new[] { "ConversationId", "MessageAt" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinCustomerServiceMessage_MpAccountId_OpenId_MessageAt",
                table: "WeixinManager_WeixinCustomerServiceMessage",
                columns: new[] { "MpAccountId", "OpenId", "MessageAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinCustomerServiceConversation");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinCustomerServiceMessage");
        }
    }
}
