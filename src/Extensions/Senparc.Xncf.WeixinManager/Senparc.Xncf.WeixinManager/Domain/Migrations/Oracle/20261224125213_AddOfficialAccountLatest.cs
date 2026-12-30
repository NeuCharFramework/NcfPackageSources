using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class AddOfficialAccountLatest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AppSecretProtected",
                table: "WeixinManager_MpAccount",
                type: "NCLOB",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Enabled",
                table: "WeixinManager_MpAccount",
                type: "NUMBER(1)",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "EncodingAESKeyProtected",
                table: "WeixinManager_MpAccount",
                type: "NCLOB",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastConnectionCheckTime",
                table: "WeixinManager_MpAccount",
                type: "TIMESTAMP(7)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastConnectionErrorCode",
                table: "WeixinManager_MpAccount",
                type: "NVARCHAR2(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LastConnectionSuccess",
                table: "WeixinManager_MpAccount",
                type: "NUMBER(1)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TokenProtected",
                table: "WeixinManager_MpAccount",
                type: "NCLOB",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinAnalyticsSnapshot",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MpAccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    SnapshotDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    MetricType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    DataJson = table.Column<string>(type: "TEXT(2000)", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinAnalyticsSnapshot", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinArticle",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MpAccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    GroupKey = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    SortOrder = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Title = table.Column<string>(type: "NVARCHAR2(120)", maxLength: 120, nullable: false),
                    Author = table.Column<string>(type: "NVARCHAR2(60)", maxLength: 60, nullable: true),
                    Digest = table.Column<string>(type: "NVARCHAR2(240)", maxLength: 240, nullable: true),
                    ContentSourceUrl = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    CurrentVersionNo = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    RemoteMediaId = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    RemotePublishId = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    RemoteUrl = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    LastPublishedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinArticle", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinArticlePublishRecord",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MpAccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    WeixinArticleId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    WeixinArticleVersionId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Operation = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    RemoteMediaId = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    RemotePublishId = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    ErrorCode = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    OperatorName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinArticlePublishRecord", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinAutoReplyRule",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MpAccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(120)", maxLength: 120, nullable: false),
                    TriggerType = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    Keywords = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ReplyType = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    ReplyContent = table.Column<string>(type: "TEXT(2000)", nullable: false),
                    Priority = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Enabled = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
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
                    Name = table.Column<string>(type: "NVARCHAR2(120)", maxLength: 120, nullable: false),
                    TargetType = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    TargetValue = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    MessageType = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    MediaId = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    RemoteMessageId = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    OperatorName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinGroupMessageTask", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinMediaAsset",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MpAccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MediaType = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    FileName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ContentType = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    Size = table.Column<long>(type: "NUMBER(19)", nullable: false),
                    RemoteMediaId = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    RemoteUrl = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    StorageKey = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    IsInlineArticleImage = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    LastSyncedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinMediaAsset", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinMenuVersion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MpAccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    VersionNo = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MenuJson = table.Column<string>(type: "TEXT(2000)", nullable: false),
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
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinMenuVersion", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinMessageRecord",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MpAccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    OpenId = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    MessageType = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    EventType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: true),
                    Content = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: true),
                    ProcessingStatus = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    ReceivedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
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
                    Name = table.Column<string>(type: "NVARCHAR2(120)", maxLength: 120, nullable: false),
                    SceneType = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    SceneValue = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Ticket = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    QrUrl = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    ExpireAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    ScanCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    LastScanAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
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
                    OpenId = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    TemplateId = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    Url = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    DataJson = table.Column<string>(type: "TEXT(2000)", nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    RemoteMessageId = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(1000)", maxLength: 1000, nullable: true),
                    OperatorName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    SentAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinTemplateMessageTask", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinArticleVersion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    WeixinArticleId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    VersionNo = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Title = table.Column<string>(type: "NVARCHAR2(120)", maxLength: 120, nullable: false),
                    Author = table.Column<string>(type: "NVARCHAR2(60)", maxLength: 60, nullable: true),
                    Digest = table.Column<string>(type: "NVARCHAR2(240)", maxLength: 240, nullable: true),
                    ContentHtml = table.Column<string>(type: "TEXT", maxLength: 2000000, nullable: false),
                    CoverMediaId = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: true),
                    CreatedBy = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: true),
                    ChangeNote = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinArticleVersion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WeixinManager_WeixinArticleVersion_WeixinManager_WeixinArticle_WeixinArticleId",
                        column: x => x.WeixinArticleId,
                        principalTable: "WeixinManager_WeixinArticle",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_MpAccount_AppId_Enabled",
                table: "WeixinManager_MpAccount",
                columns: new[] { "AppId", "Enabled" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinAnalyticsSnapshot_MpAccountId_SnapshotDate_MetricType",
                table: "WeixinManager_WeixinAnalyticsSnapshot",
                columns: new[] { "MpAccountId", "SnapshotDate", "MetricType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinArticle_MpAccountId_GroupKey_SortOrder",
                table: "WeixinManager_WeixinArticle",
                columns: new[] { "MpAccountId", "GroupKey", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinArticle_MpAccountId_Status_LastUpdateTime",
                table: "WeixinManager_WeixinArticle",
                columns: new[] { "MpAccountId", "Status", "LastUpdateTime" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinArticlePublishRecord_MpAccountId_WeixinArticleId_AddTime",
                table: "WeixinManager_WeixinArticlePublishRecord",
                columns: new[] { "MpAccountId", "WeixinArticleId", "AddTime" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinArticlePublishRecord_Status",
                table: "WeixinManager_WeixinArticlePublishRecord",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinArticleVersion_WeixinArticleId_VersionNo",
                table: "WeixinManager_WeixinArticleVersion",
                columns: new[] { "WeixinArticleId", "VersionNo" },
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
                name: "IX_WeixinManager_WeixinMediaAsset_MpAccountId_MediaType_Status",
                table: "WeixinManager_WeixinMediaAsset",
                columns: new[] { "MpAccountId", "MediaType", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinMediaAsset_MpAccountId_RemoteMediaId",
                table: "WeixinManager_WeixinMediaAsset",
                columns: new[] { "MpAccountId", "RemoteMediaId" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinMenuVersion_MpAccountId_Status",
                table: "WeixinManager_WeixinMenuVersion",
                columns: new[] { "MpAccountId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinMenuVersion_MpAccountId_VersionNo",
                table: "WeixinManager_WeixinMenuVersion",
                columns: new[] { "MpAccountId", "VersionNo" },
                unique: true);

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
                name: "WeixinManager_WeixinArticlePublishRecord");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinArticleVersion");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinAutoReplyRule");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinGroupMessageTask");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinMediaAsset");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinMenuVersion");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinMessageRecord");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinQrCodeCampaign");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinTemplateMessageTask");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinArticle");

            migrationBuilder.DropIndex(
                name: "IX_WeixinManager_MpAccount_AppId_Enabled",
                table: "WeixinManager_MpAccount");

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
