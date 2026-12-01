using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.SystemManager.Domain.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Add_LoopingChangeSet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SYSTEM_MANAGER_LoopingChangeSet",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    ChangeSetId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    OwnerId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ActorId = table.Column<string>(type: "NVARCHAR2(150)", maxLength: 150, nullable: true),
                    TargetType = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    TargetId = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    BaseRevision = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    ProposedRevision = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    Intent = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: false),
                    RiskClass = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    FilesOrObjectsJson = table.Column<string>(type: "NCLOB", maxLength: 4000, nullable: true),
                    DiffSummary = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    SecretHandling = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    ValidationPlan = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Status = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ApprovalState = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    PublishState = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ParentChangeSetId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    RollbackRef = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SYSTEM_MANAGER_LoopingChangeSet", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SYSTEM_MANAGER_LoopingChangeSet");
        }
    }
}
