using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Senparc.Xncf.SenMapic.Domain.Migrations.PostgreSQL
{
    /// <inheritdoc />
    public partial class AddCrawlTaskTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Senparc_SenMapic_SenMapicTask",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "text", nullable: true),
                    StartUrl = table.Column<string>(type: "text", nullable: true),
                    MaxThread = table.Column<int>(type: "integer", nullable: false),
                    MaxBuildMinutes = table.Column<int>(type: "integer", nullable: false),
                    MaxDeep = table.Column<int>(type: "integer", nullable: false),
                    MaxPageCount = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    StartTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    EndTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CrawledPages = table.Column<int>(type: "integer", nullable: false),
                    ErrorMessage = table.Column<string>(type: "text", nullable: true),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Senparc_SenMapic_SenMapicTask", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Senparc_SenMapic_SenMapicTaskItem",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TaskId = table.Column<int>(type: "integer", nullable: false),
                    Url = table.Column<string>(type: "text", nullable: true),
                    ParentUrl = table.Column<string>(type: "text", nullable: true),
                    Deep = table.Column<int>(type: "integer", nullable: false),
                    CrawlTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    PageSize = table.Column<long>(type: "bigint", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: true),
                    ResponseMillionSeconds = table.Column<int>(type: "integer", nullable: false),
                    Html = table.Column<string>(type: "text", nullable: true),
                    Result = table.Column<int>(type: "integer", nullable: false),
                    TitleHtml = table.Column<string>(type: "text", nullable: true),
                    MarkDownHtmlContent = table.Column<string>(type: "text", nullable: true),
                    SizeKB = table.Column<double>(type: "double precision", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    Keywords = table.Column<string>(type: "text", nullable: true),
                    ContentType = table.Column<string>(type: "text", nullable: true),
                    StatusCode = table.Column<int>(type: "integer", nullable: false),
                    ErrorMessage = table.Column<string>(type: "text", nullable: true),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Senparc_SenMapic_SenMapicTaskItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Senparc_SenMapic_SenMapicTaskItem_Senparc_SenMapic_SenMapic~",
                        column: x => x.TaskId,
                        principalTable: "Senparc_SenMapic_SenMapicTask",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Senparc_SenMapic_SenMapicTaskItem_TaskId",
                table: "Senparc_SenMapic_SenMapicTaskItem",
                column: "TaskId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Senparc_SenMapic_SenMapicTaskItem");

            migrationBuilder.DropTable(
                name: "Senparc_SenMapic_SenMapicTask");
        }
    }
}
