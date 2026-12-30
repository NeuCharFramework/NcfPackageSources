using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.PostgreSQL
{
    /// <inheritdoc />
    public partial class AddOpenPlatformAuthorizers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinOpenPlatformAuthorizer",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PlatformAccountId = table.Column<int>(type: "integer", nullable: false),
                    AuthorizerAppId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    AuthorizerRefreshTokenProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    AuthorizerAccessTokenProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    AccessTokenExpiresAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    NickName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    PrincipalName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ServiceTypeInfo = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    FuncInfoJson = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("PK_WeixinManager_WeixinOpenPlatformAuthorizer", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinOpenPlatformAuthorizer_Enabled",
                table: "WeixinManager_WeixinOpenPlatformAuthorizer",
                column: "Enabled");

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinOpenPlatformAuthorizer_PlatformAccountI~",
                table: "WeixinManager_WeixinOpenPlatformAuthorizer",
                columns: new[] { "PlatformAccountId", "AuthorizerAppId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinOpenPlatformAuthorizer");
        }
    }
}
