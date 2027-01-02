using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.SenMapic.Domain.Migrations.Dm
{
    /// <inheritdoc />
    public partial class SaveTaskHtmlToAppData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Senparc_SenMapic_Color",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("Dm:Identity", "1, 1"),
                    Red = table.Column<int>(type: "INT", nullable: false),
                    Green = table.Column<int>(type: "INT", nullable: false),
                    Blue = table.Column<int>(type: "INT", nullable: false),
                    AdditionNote = table.Column<string>(type: "NVARCHAR2(32767)", nullable: true),
                    Flag = table.Column<bool>(type: "BIT", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    TenantId = table.Column<int>(type: "INT", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Senparc_SenMapic_Color", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Senparc_SenMapic_SenMapicTask",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("Dm:Identity", "1, 1"),
                    Name = table.Column<string>(type: "NVARCHAR2(32767)", nullable: true),
                    StartUrl = table.Column<string>(type: "NVARCHAR2(32767)", nullable: true),
                    MaxThread = table.Column<int>(type: "INT", nullable: false),
                    MaxBuildMinutes = table.Column<int>(type: "INT", nullable: false),
                    MaxDeep = table.Column<int>(type: "INT", nullable: false),
                    MaxPageCount = table.Column<int>(type: "INT", nullable: false),
                    SaveHtmlToAppData = table.Column<bool>(type: "BIT", nullable: false),
                    Status = table.Column<int>(type: "INT", nullable: false),
                    StartTime = table.Column<DateTime>(type: "TIMESTAMP", nullable: true),
                    EndTime = table.Column<DateTime>(type: "TIMESTAMP", nullable: true),
                    CrawledPages = table.Column<int>(type: "INT", nullable: false),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(32767)", nullable: true),
                    Flag = table.Column<bool>(type: "BIT", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    TenantId = table.Column<int>(type: "INT", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Senparc_SenMapic_SenMapicTask", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Senparc_SenMapic_SenMapicTaskItem",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("Dm:Identity", "1, 1"),
                    TaskId = table.Column<int>(type: "INT", nullable: false),
                    Url = table.Column<string>(type: "NVARCHAR2(32767)", nullable: true),
                    ParentUrl = table.Column<string>(type: "NVARCHAR2(32767)", nullable: true),
                    Deep = table.Column<int>(type: "INT", nullable: false),
                    CrawlTime = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    PageSize = table.Column<long>(type: "BIGINT", nullable: false),
                    Title = table.Column<string>(type: "NVARCHAR2(32767)", nullable: true),
                    ResponseMillionSeconds = table.Column<int>(type: "INT", nullable: false),
                    Html = table.Column<string>(type: "NVARCHAR2(32767)", nullable: true),
                    Result = table.Column<int>(type: "INT", nullable: false),
                    TitleHtml = table.Column<string>(type: "NVARCHAR2(32767)", nullable: true),
                    MarkDownHtmlContent = table.Column<string>(type: "NVARCHAR2(32767)", nullable: true),
                    SizeKB = table.Column<double>(type: "FLOAT", nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(32767)", nullable: true),
                    Keywords = table.Column<string>(type: "NVARCHAR2(32767)", nullable: true),
                    ContentType = table.Column<string>(type: "NVARCHAR2(32767)", nullable: true),
                    StatusCode = table.Column<int>(type: "INT", nullable: false),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(32767)", nullable: true),
                    Flag = table.Column<bool>(type: "BIT", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    TenantId = table.Column<int>(type: "INT", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Senparc_SenMapic_SenMapicTaskItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Senparc_SenMapic_SenMapicTaskItem_Senparc_SenMapic_SenMapicTask_TaskId",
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
                name: "Senparc_SenMapic_Color");

            migrationBuilder.DropTable(
                name: "Senparc_SenMapic_SenMapicTaskItem");

            migrationBuilder.DropTable(
                name: "Senparc_SenMapic_SenMapicTask");
        }
    }
}
