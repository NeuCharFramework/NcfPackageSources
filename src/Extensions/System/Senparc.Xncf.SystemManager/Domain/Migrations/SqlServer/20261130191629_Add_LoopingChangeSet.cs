using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.SystemManager.Domain.Migrations.SqlServer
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
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChangeSetId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    OwnerId = table.Column<int>(type: "int", nullable: false),
                    ActorId = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    TargetType = table.Column<int>(type: "int", nullable: false),
                    TargetId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    BaseRevision = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ProposedRevision = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Intent = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    RiskClass = table.Column<int>(type: "int", nullable: false),
                    FilesOrObjectsJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    DiffSummary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecretHandling = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ValidationPlan = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ApprovalState = table.Column<int>(type: "int", nullable: false),
                    PublishState = table.Column<int>(type: "int", nullable: false),
                    ParentChangeSetId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    RollbackRef = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Flag = table.Column<bool>(type: "bit", nullable: false),
                    AddTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AdminRemark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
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
