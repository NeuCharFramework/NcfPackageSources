using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.PostgreSQL
{
    /// <inheritdoc />
    public partial class AddOfficialArticleGroup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GroupKey",
                table: "WeixinManager_WeixinArticle",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "WeixinManager_WeixinArticle",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinArticle_MpAccountId_GroupKey_SortOrder",
                table: "WeixinManager_WeixinArticle",
                columns: new[] { "MpAccountId", "GroupKey", "SortOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WeixinManager_WeixinArticle_MpAccountId_GroupKey_SortOrder",
                table: "WeixinManager_WeixinArticle");

            migrationBuilder.DropColumn(
                name: "GroupKey",
                table: "WeixinManager_WeixinArticle");

            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "WeixinManager_WeixinArticle");
        }
    }
}
