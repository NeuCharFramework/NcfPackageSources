using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.PostgreSQL
{
    /// <inheritdoc />
    public partial class AddOfficialAccountContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE WeixinManager_MpAccount SET Enabled = TRUE WHERE Enabled = FALSE");

            migrationBuilder.AlterColumn<bool>(
                name: "Enabled",
                table: "WeixinManager_MpAccount",
                type: "boolean",
                nullable: false,
                defaultValue: true,
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinArticle",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MpAccountId = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Author = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    Digest = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    ContentSourceUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    CurrentVersionNo = table.Column<int>(type: "integer", nullable: false),
                    RemoteMediaId = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RemotePublishId = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RemoteUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    LastPublishedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinArticle", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinArticlePublishRecord",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MpAccountId = table.Column<int>(type: "integer", nullable: false),
                    WeixinArticleId = table.Column<int>(type: "integer", nullable: false),
                    WeixinArticleVersionId = table.Column<int>(type: "integer", nullable: false),
                    Operation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RemoteMediaId = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RemotePublishId = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ErrorCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ErrorMessage = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    OperatorName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinArticlePublishRecord", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinMediaAsset",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MpAccountId = table.Column<int>(type: "integer", nullable: false),
                    MediaType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FileName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Size = table.Column<long>(type: "bigint", nullable: false),
                    RemoteMediaId = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RemoteUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    StorageKey = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    IsInlineArticleImage = table.Column<bool>(type: "boolean", nullable: false),
                    LastSyncedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinMediaAsset", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinArticleVersion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WeixinArticleId = table.Column<int>(type: "integer", nullable: false),
                    VersionNo = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Author = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    Digest = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    ContentHtml = table.Column<string>(type: "TEXT", maxLength: 2000000, nullable: false),
                    CoverMediaId = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ChangeNote = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinArticleVersion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WeixinManager_WeixinArticleVersion_WeixinManager_WeixinArti~",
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
                name: "IX_WeixinManager_WeixinArticle_MpAccountId_Status_LastUpdateTi~",
                table: "WeixinManager_WeixinArticle",
                columns: new[] { "MpAccountId", "Status", "LastUpdateTime" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinArticlePublishRecord_MpAccountId_Weixin~",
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
                name: "IX_WeixinManager_WeixinMediaAsset_MpAccountId_MediaType_Status",
                table: "WeixinManager_WeixinMediaAsset",
                columns: new[] { "MpAccountId", "MediaType", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinMediaAsset_MpAccountId_RemoteMediaId",
                table: "WeixinManager_WeixinMediaAsset",
                columns: new[] { "MpAccountId", "RemoteMediaId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinArticlePublishRecord");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinArticleVersion");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinMediaAsset");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinArticle");

            migrationBuilder.DropIndex(
                name: "IX_WeixinManager_MpAccount_AppId_Enabled",
                table: "WeixinManager_MpAccount");

            migrationBuilder.AlterColumn<bool>(
                name: "Enabled",
                table: "WeixinManager_MpAccount",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldDefaultValue: true);
        }
    }
}
