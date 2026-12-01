using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.SystemManager.Domain.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Add_LoopFeedback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SYSTEM_MANAGER_LoopFeedback",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    FeedbackId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    OwnerId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    TargetId = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    TargetType = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Category = table.Column<string>(type: "NVARCHAR2(120)", maxLength: 120, nullable: false),
                    Summary = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: false),
                    Source = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Severity = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Disposition = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ChangeSetId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    EvidenceId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    CorrelationId = table.Column<string>(type: "NVARCHAR2(150)", maxLength: 150, nullable: true),
                    ObservedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SYSTEM_MANAGER_LoopFeedback", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SYSTEM_MANAGER_LoopFeedback");
        }
    }
}
