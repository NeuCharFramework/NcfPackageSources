using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Senparc.Xncf.WeixinManager.Domain.Migrations.PostgreSQL
{
    /// <inheritdoc />
    public partial class AddWeixinPlatformAccount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WeixinManager_WeixinClawAccount_IlinkBotId",
                table: "WeixinManager_WeixinClawAccount");

            migrationBuilder.CreateTable(
                name: "WeixinManager_WeixinPlatformAccount",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PlatformType = table.Column<int>(type: "integer", nullable: false),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    WeixinAppId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    WeixinAppSecretProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    TokenProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    EncodingAESKeyProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    WxOpenAppId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    WxOpenAppSecretProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    WxOpenTokenProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    WxOpenEncodingAESKeyProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    WeixinCorpId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    WeixinCorpAgentId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    WeixinCorpSecretProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    WeixinCorpTokenProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    WeixinCorpEncodingAESKeyProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    TenPayV3AppId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TenPayV3AppSecretProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    TenPayV3SubAppId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TenPayV3SubAppSecretProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    TenPayV3MchId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TenPayV3SubMchId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TenPayV3KeyProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    TenPayV3CertPath = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    TenPayV3CertSecretProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    TenPayV3PrivateKeyProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    TenPayV3SerialNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TenPayV3ApiV3KeyProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    TenPayV3TenPayPubKeyProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    TenPayV3TenPayPubKeyId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TenPayV3TenpayNotify = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    TenPayV3WxOpenTenpayNotify = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    EncryptionType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ComponentAppId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ComponentSecretProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ComponentTokenProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ComponentEncodingAESKeyProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    AgentUrl = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    AgentTokenProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    SenparcWechatAgentKeyProtected = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeixinManager_WeixinPlatformAccount", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinClawAccount_IlinkBotId",
                table: "WeixinManager_WeixinClawAccount",
                column: "IlinkBotId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_WeixinManager_WeixinClawMessageReceipt_WeixinManager_Weixin~",
                table: "WeixinManager_WeixinClawMessageReceipt",
                column: "WeixinClawAccountId",
                principalTable: "WeixinManager_WeixinClawAccount",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WeixinManager_WeixinClawMessageReceipt_WeixinManager_Weixin~",
                table: "WeixinManager_WeixinClawMessageReceipt");

            migrationBuilder.DropTable(
                name: "WeixinManager_WeixinPlatformAccount");

            migrationBuilder.DropIndex(
                name: "IX_WeixinManager_WeixinClawAccount_IlinkBotId",
                table: "WeixinManager_WeixinClawAccount");

            migrationBuilder.CreateIndex(
                name: "IX_WeixinManager_WeixinClawAccount_IlinkBotId",
                table: "WeixinManager_WeixinClawAccount",
                column: "IlinkBotId");
        }
    }
}
