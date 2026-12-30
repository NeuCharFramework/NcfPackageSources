using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class UseUnicodeLongTextForWeixinManager : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "DataJson",
                table: "WeixinManager_WeixinTemplateMessageTask",
                type: "NCLOB",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "TEXT(2000)");

            migrationBuilder.AlterColumn<string>(
                name: "Content",
                table: "WeixinManager_WeixinMessageRecord",
                type: "NCLOB",
                maxLength: 4000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 4000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "MenuJson",
                table: "WeixinManager_WeixinMenuVersion",
                type: "NCLOB",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "TEXT(2000)");

            migrationBuilder.AlterColumn<string>(
                name: "ReplyContent",
                table: "WeixinManager_WeixinAutoReplyRule",
                type: "NCLOB",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "TEXT(2000)");

            migrationBuilder.AlterColumn<string>(
                name: "ContentHtml",
                table: "WeixinManager_WeixinArticleVersion",
                type: "NCLOB",
                maxLength: 2000000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 2000000);

            migrationBuilder.AlterColumn<string>(
                name: "DataJson",
                table: "WeixinManager_WeixinAnalyticsSnapshot",
                type: "NCLOB",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "TEXT(2000)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "DataJson",
                table: "WeixinManager_WeixinTemplateMessageTask",
                type: "TEXT(2000)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "NCLOB");

            migrationBuilder.AlterColumn<string>(
                name: "Content",
                table: "WeixinManager_WeixinMessageRecord",
                type: "TEXT",
                maxLength: 4000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "NCLOB",
                oldMaxLength: 4000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "MenuJson",
                table: "WeixinManager_WeixinMenuVersion",
                type: "TEXT(2000)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "NCLOB");

            migrationBuilder.AlterColumn<string>(
                name: "ReplyContent",
                table: "WeixinManager_WeixinAutoReplyRule",
                type: "TEXT(2000)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "NCLOB");

            migrationBuilder.AlterColumn<string>(
                name: "ContentHtml",
                table: "WeixinManager_WeixinArticleVersion",
                type: "TEXT",
                maxLength: 2000000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "NCLOB",
                oldMaxLength: 2000000);

            migrationBuilder.AlterColumn<string>(
                name: "DataJson",
                table: "WeixinManager_WeixinAnalyticsSnapshot",
                type: "TEXT(2000)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "NCLOB");
        }
    }
}
