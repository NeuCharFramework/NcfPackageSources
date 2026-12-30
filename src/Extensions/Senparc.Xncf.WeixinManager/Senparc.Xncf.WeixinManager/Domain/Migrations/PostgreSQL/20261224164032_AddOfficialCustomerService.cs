using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.PostgreSQL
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
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MpAccountId = table.Column<int>(type: "integer", nullable: false),
                    OpenId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    AssignedAdminUserId = table.Column<int>(type: "integer", nullable: true),
                    LastMessagePreview = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    UnreadCount = table.Column<int>(type: "integer", nullable: false),
                    LastMessageAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinCustomerServiceConversation", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinCustomerServiceMessage",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ConversationId = table.Column<int>(type: "integer", nullable: false),
                    MpAccountId = table.Column<int>(type: "integer", nullable: false),
                    OpenId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Direction = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    MessageType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Content = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    MediaId = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    OperatorAdminUserId = table.Column<int>(type: "integer", nullable: true),
                    RemoteMessageId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ErrorMessage = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    MessageAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinCustomerServiceMessage", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinCustomerServiceConversation_MpAccountI~1",
                table: "WeixinManager_WeixinCustomerServiceConversation",
                columns: new[] { "MpAccountId", "AssignedAdminUserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinCustomerServiceConversation_MpAccountI~2",
                table: "WeixinManager_WeixinCustomerServiceConversation",
                columns: new[] { "MpAccountId", "Status", "LastMessageAt" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinCustomerServiceConversation_MpAccountId~",
                table: "WeixinManager_WeixinCustomerServiceConversation",
                columns: new[] { "MpAccountId", "OpenId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinCustomerServiceMessage_ConversationId_M~",
                table: "WeixinManager_WeixinCustomerServiceMessage",
                columns: new[] { "ConversationId", "MessageAt" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinCustomerServiceMessage_MpAccountId_Open~",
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
