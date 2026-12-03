using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.AIKernel.Domain.Migrations.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Add_FineTuningRuntimeDeploymentRegistry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Senparc_AIKernel_AIFineTuningRuntimeDeployment",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    ModelProposalId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    OwnerId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    RuntimeAlias = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    RuntimeId = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    ModelId = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    BaseModelFingerprint = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    Endpoint = table.Column<string>(type: "NVARCHAR2(250)", maxLength: 250, nullable: false),
                    State = table.Column<string>(type: "NVARCHAR2(32)", maxLength: 32, nullable: false),
                    LastProbeUtc = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastCanaryUtc = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    PublishedUtc = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    RolledBackUtc = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastErrorCode = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: false),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Senparc_AIKernel_AIFineTuningRuntimeDeployment", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Senparc_AIKernel_AIFineTuningRuntimeDeployment");
        }
    }
}
