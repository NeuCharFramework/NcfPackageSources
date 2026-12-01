using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.SystemManager.Domain.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Add_LoopingChangeSetEvidenceApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "SYSTEM_MANAGER_LoopingChangeSet",
                type: "TIMESTAMP(7)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovedBy",
                table: "SYSTEM_MANAGER_LoopingChangeSet",
                type: "NVARCHAR2(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SYSTEM_MANAGER_LoopingChangeSetEvidence",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    ChangeSetId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    EvidenceType = table.Column<string>(type: "NVARCHAR2(80)", maxLength: 80, nullable: false),
                    Status = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    Summary = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: false),
                    Fingerprint = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: true),
                    ActorId = table.Column<string>(type: "NVARCHAR2(150)", maxLength: 150, nullable: true),
                    TestName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    WorkspaceRevision = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SYSTEM_MANAGER_LoopingChangeSetEvidence", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SYSTEM_MANAGER_LoopingChangeSetEvidence");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "SYSTEM_MANAGER_LoopingChangeSet");

            migrationBuilder.DropColumn(
                name: "ApprovedBy",
                table: "SYSTEM_MANAGER_LoopingChangeSet");
        }
    }
}
