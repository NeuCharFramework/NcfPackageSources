using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.AIKernel.Domain.Migrations.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Add_FineTuningCanaryRun : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Senparc_AIKernel_AIFineTuningCanaryRun",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    ModelProposalId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    OwnerId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    RuntimeId = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    ModelId = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    BaseModelFingerprint = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    State = table.Column<string>(type: "NVARCHAR2(32)", maxLength: 32, nullable: false),
                    StartedUtc = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    FinishedUtc = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    RequestCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    SuccessCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    FailureCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MaxResponseMilliseconds = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ErrorCode = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: false),
                    EvidenceJson = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: false),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Senparc_AIKernel_AIFineTuningCanaryRun", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Senparc_AIKernel_AIFineTuningCanaryRun");
        }
    }
}
