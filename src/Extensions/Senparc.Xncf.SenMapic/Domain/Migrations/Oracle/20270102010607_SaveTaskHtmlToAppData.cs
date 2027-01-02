using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.SenMapic.Domain.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class SaveTaskHtmlToAppData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Senparc_SenMapic_SenMapicTask",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    Name = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    StartUrl = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    MaxThread = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MaxBuildMinutes = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MaxDeep = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MaxPageCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    SaveHtmlToAppData = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Status = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    StartTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    EndTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    CrawledPages = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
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
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TaskId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Url = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    ParentUrl = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Deep = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    CrawlTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    PageSize = table.Column<long>(type: "NUMBER(19)", nullable: false),
                    Title = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    ResponseMillionSeconds = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Html = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Result = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    TitleHtml = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    MarkDownHtmlContent = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    SizeKB = table.Column<double>(type: "BINARY_DOUBLE", nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Keywords = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    ContentType = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    StatusCode = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ErrorMessage = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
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
                name: "Senparc_SenMapic_SenMapicTaskItem");

            migrationBuilder.DropTable(
                name: "Senparc_SenMapic_SenMapicTask");
        }
    }
}
