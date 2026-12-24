using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.Oracle
{
    public partial class AddOfficialAccountContent : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE WeixinManager_MpAccount SET Enabled = 1 WHERE Enabled = 0");

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinArticle",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false).Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MpAccountId = table.Column<int>(type: "NUMBER(10)", nullable: false),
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
                constraints: table => table.PrimaryKey("PK_WeixinManager_WeixinArticle", x => x.Id));

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinArticlePublishRecord",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false).Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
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
                constraints: table => table.PrimaryKey("PK_WeixinManager_WeixinArticlePublishRecord", x => x.Id));

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinMediaAsset",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false).Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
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
                constraints: table => table.PrimaryKey("PK_WeixinManager_WeixinMediaAsset", x => x.Id));

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinArticleVersion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false).Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    WeixinArticleId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    VersionNo = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Title = table.Column<string>(type: "NVARCHAR2(120)", maxLength: 120, nullable: false),
                    Author = table.Column<string>(type: "NVARCHAR2(60)", maxLength: 60, nullable: true),
                    Digest = table.Column<string>(type: "NVARCHAR2(240)", maxLength: 240, nullable: true),
                    ContentHtml = table.Column<string>(type: "NCLOB", maxLength: 2000000, nullable: false),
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
                    table.ForeignKey("FK_WeixinManager_WeixinArticleVersion_WeixinManager_WeixinArticle_WeixinArticleId",
                        x => x.WeixinArticleId, "WeixinManager_WeixinArticle", "Id", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex("IX_WeixinManager_MpAccount_AppId_Enabled", "WeixinManager_MpAccount", new[] { "AppId", "Enabled" });
            migrationBuilder.CreateIndex("IX_WeixinManager_WeixinArticle_MpAccountId_Status_LastUpdateTime", "WeixinManager_WeixinArticle", new[] { "MpAccountId", "Status", "LastUpdateTime" });
            migrationBuilder.CreateIndex("IX_WeixinManager_WeixinArticlePublishRecord_MpAccountId_WeixinArticleId_AddTime", "WeixinManager_WeixinArticlePublishRecord", new[] { "MpAccountId", "WeixinArticleId", "AddTime" });
            migrationBuilder.CreateIndex("IX_WeixinManager_WeixinArticlePublishRecord_Status", "WeixinManager_WeixinArticlePublishRecord", "Status");
            migrationBuilder.CreateIndex("IX_WeixinManager_WeixinArticleVersion_WeixinArticleId_VersionNo", "WeixinManager_WeixinArticleVersion", new[] { "WeixinArticleId", "VersionNo" }, unique: true);
            migrationBuilder.CreateIndex("IX_WeixinManager_WeixinMediaAsset_MpAccountId_MediaType_Status", "WeixinManager_WeixinMediaAsset", new[] { "MpAccountId", "MediaType", "Status" });
            migrationBuilder.CreateIndex("IX_WeixinManager_WeixinMediaAsset_MpAccountId_RemoteMediaId", "WeixinManager_WeixinMediaAsset", new[] { "MpAccountId", "RemoteMediaId" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable("WeixinManager_WeixinArticlePublishRecord");
            migrationBuilder.DropTable("WeixinManager_WeixinArticleVersion");
            migrationBuilder.DropTable("WeixinManager_WeixinMediaAsset");
            migrationBuilder.DropTable("WeixinManager_WeixinArticle");
            migrationBuilder.DropIndex("IX_WeixinManager_MpAccount_AppId_Enabled", "WeixinManager_MpAccount");
        }
    }
}
