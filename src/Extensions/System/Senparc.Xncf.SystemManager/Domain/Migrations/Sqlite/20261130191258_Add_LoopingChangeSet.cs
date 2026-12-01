using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.SystemManager.Domain.Migrations.Sqlite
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
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ChangeSetId = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    OwnerId = table.Column<int>(type: "INTEGER", nullable: false),
                    ActorId = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                    TargetType = table.Column<int>(type: "INTEGER", nullable: false),
                    TargetId = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    BaseRevision = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    ProposedRevision = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Intent = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    RiskClass = table.Column<int>(type: "INTEGER", nullable: false),
                    FilesOrObjectsJson = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: true),
                    DiffSummary = table.Column<string>(type: "TEXT", nullable: true),
                    SecretHandling = table.Column<string>(type: "TEXT", nullable: true),
                    ValidationPlan = table.Column<string>(type: "TEXT", nullable: true),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    ApprovalState = table.Column<int>(type: "INTEGER", nullable: false),
                    PublishState = table.Column<int>(type: "INTEGER", nullable: false),
                    ParentChangeSetId = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    RollbackRef = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Flag = table.Column<bool>(type: "INTEGER", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TenantId = table.Column<int>(type: "INTEGER", nullable: false),
                    AdminRemark = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true)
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
