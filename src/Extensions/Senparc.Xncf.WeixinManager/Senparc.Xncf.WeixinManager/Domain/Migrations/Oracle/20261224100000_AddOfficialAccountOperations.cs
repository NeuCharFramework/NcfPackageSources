using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class AddOfficialAccountOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinAnalyticsSnapshot",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MpAccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    SnapshotDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    MetricType = table.Column<string>(type: "NVARCHAR2(50)", nullable: false),
                    DataJson = table.Column<string>(type: "NCLOB", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(30)", nullable: true),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(1000)", nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinAnalyticsSnapshot", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinAutoReplyRule",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MpAccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(120)", nullable: false),
                    TriggerType = table.Column<string>(type: "NVARCHAR2(30)", nullable: false),
                    Keywords = table.Column<string>(type: "NVARCHAR2(1000)", nullable: true),
                    ReplyType = table.Column<string>(type: "NVARCHAR2(30)", nullable: false),
                    ReplyContent = table.Column<string>(type: "NCLOB", nullable: false),
                    Priority = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Enabled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinAutoReplyRule", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinGroupMessageTask",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MpAccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(120)", nullable: false),
                    TargetType = table.Column<string>(type: "NVARCHAR2(30)", nullable: false),
                    TargetValue = table.Column<string>(type: "NVARCHAR2(200)", nullable: true),
                    MessageType = table.Column<string>(type: "NVARCHAR2(30)", nullable: false),
                    MediaId = table.Column<string>(type: "NVARCHAR2(500)", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(30)", nullable: false),
                    RemoteMessageId = table.Column<string>(type: "NVARCHAR2(100)", nullable: true),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(1000)", nullable: true),
                    OperatorName = table.Column<string>(type: "NVARCHAR2(100)", nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinGroupMessageTask", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinMessageRecord",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MpAccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    OpenId = table.Column<string>(type: "NVARCHAR2(100)", nullable: false),
                    MessageType = table.Column<string>(type: "NVARCHAR2(30)", nullable: false),
                    EventType = table.Column<string>(type: "NVARCHAR2(50)", nullable: true),
                    Content = table.Column<string>(type: "NVARCHAR2(4000)", nullable: true),
                    ProcessingStatus = table.Column<string>(type: "NVARCHAR2(30)", nullable: true),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(1000)", nullable: true),
                    ReceivedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinMessageRecord", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinQrCodeCampaign",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MpAccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(120)", nullable: false),
                    SceneType = table.Column<string>(type: "NVARCHAR2(30)", nullable: false),
                    SceneValue = table.Column<string>(type: "NVARCHAR2(100)", nullable: false),
                    Ticket = table.Column<string>(type: "NVARCHAR2(500)", nullable: true),
                    QrUrl = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    ExpireAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    ScanCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    LastScanAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(30)", nullable: false),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinQrCodeCampaign", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinTemplateMessageTask",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MpAccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    OpenId = table.Column<string>(type: "NVARCHAR2(100)", nullable: false),
                    TemplateId = table.Column<string>(type: "NVARCHAR2(200)", nullable: false),
                    Url = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    DataJson = table.Column<string>(type: "NCLOB", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(30)", nullable: false),
                    RemoteMessageId = table.Column<string>(type: "NVARCHAR2(100)", nullable: true),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(1000)", nullable: true),
                    OperatorName = table.Column<string>(type: "NVARCHAR2(100)", nullable: true),
                    SentAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinTemplateMessageTask", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinAnalyticsSnapshot_MpAccountId_SnapshotDate_MetricType",
                table: "WeixinManager_WeixinAnalyticsSnapshot",
                columns: new[] { "MpAccountId", "SnapshotDate", "MetricType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinAutoReplyRule_MpAccountId_TriggerType_Enabled_Priority",
                table: "WeixinManager_WeixinAutoReplyRule",
                columns: new[] { "MpAccountId", "TriggerType", "Enabled", "Priority" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinGroupMessageTask_MpAccountId_Status_AddTime",
                table: "WeixinManager_WeixinGroupMessageTask",
                columns: new[] { "MpAccountId", "Status", "AddTime" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinMessageRecord_MpAccountId_OpenId_ReceivedAt",
                table: "WeixinManager_WeixinMessageRecord",
                columns: new[] { "MpAccountId", "OpenId", "ReceivedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinMessageRecord_MpAccountId_ProcessingStatus",
                table: "WeixinManager_WeixinMessageRecord",
                columns: new[] { "MpAccountId", "ProcessingStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinQrCodeCampaign_MpAccountId_SceneValue",
                table: "WeixinManager_WeixinQrCodeCampaign",
                columns: new[] { "MpAccountId", "SceneValue" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinQrCodeCampaign_MpAccountId_Status",
                table: "WeixinManager_WeixinQrCodeCampaign",
                columns: new[] { "MpAccountId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinTemplateMessageTask_MpAccountId_Status_AddTime",
                table: "WeixinManager_WeixinTemplateMessageTask",
                columns: new[] { "MpAccountId", "Status", "AddTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinAnalyticsSnapshot");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinAutoReplyRule");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinGroupMessageTask");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinMessageRecord");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinQrCodeCampaign");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinTemplateMessageTask");
        }
    }
}
