using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.NeuChar.Domain.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class Add_NeuChar_Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NEUCHAR_NeuCharMemoryState",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Revision = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Payload = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    Flag = table.Column<bool>(type: "bit", nullable: false),
                    AddTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AdminRemark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NEUCHAR_NeuCharMemoryState", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NEUCHAR_NeuCharSession",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    LastMessageTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    WorkspaceId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    WorkspaceWriteEnabled = table.Column<bool>(type: "bit", nullable: false),
                    WorkspaceCliEnabled = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: true),
                    HasUnread = table.Column<bool>(type: "bit", nullable: false),
                    Flag = table.Column<bool>(type: "bit", nullable: false),
                    AddTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AdminRemark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NEUCHAR_NeuCharSession", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NEUCHAR_NeuCharMessage",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    RoleType = table.Column<int>(type: "int", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AttachmentsJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PromptReferencesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    UserFeedback = table.Column<int>(type: "int", nullable: false),
                    ModelIdentifier = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TrajectoryId = table.Column<int>(type: "int", nullable: true),
                    TrajectorySequence = table.Column<int>(type: "int", nullable: true),
                    Flag = table.Column<bool>(type: "bit", nullable: false),
                    AddTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AdminRemark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NEUCHAR_NeuCharMessage", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NEUCHAR_NeuCharMessage_NEUCHAR_NeuCharSession_SessionId",
                        column: x => x.SessionId,
                        principalTable: "NEUCHAR_NeuCharSession",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NEUCHAR_NeuCharSessionModule",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    XncfModuleUid = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModuleName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ModuleVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AddedTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Flag = table.Column<bool>(type: "bit", nullable: false),
                    AddTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AdminRemark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NEUCHAR_NeuCharSessionModule", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NEUCHAR_NeuCharSessionModule_NEUCHAR_NeuCharSession_SessionId",
                        column: x => x.SessionId,
                        principalTable: "NEUCHAR_NeuCharSession",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NEUCHAR_NeuCharSessionWorkflow",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    WorkflowId = table.Column<int>(type: "int", nullable: false),
                    WorkflowName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    WorkflowDescription = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    AddedTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Flag = table.Column<bool>(type: "bit", nullable: false),
                    AddTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AdminRemark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NEUCHAR_NeuCharSessionWorkflow", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NEUCHAR_NeuCharSessionWorkflow_NEUCHAR_NeuCharSession_SessionId",
                        column: x => x.SessionId,
                        principalTable: "NEUCHAR_NeuCharSession",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NEUCHAR_NeuCharTrajectory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ParentTrajectoryId = table.Column<int>(type: "int", nullable: true),
                    ForkFromSequence = table.Column<int>(type: "int", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Mode = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FinishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastSequence = table.Column<int>(type: "int", nullable: false),
                    ModelIdentifier = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SessionStateJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Flag = table.Column<bool>(type: "bit", nullable: false),
                    AddTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AdminRemark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NEUCHAR_NeuCharTrajectory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NEUCHAR_NeuCharTrajectory_NEUCHAR_NeuCharSession_SessionId",
                        column: x => x.SessionId,
                        principalTable: "NEUCHAR_NeuCharSession",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NEUCHAR_NeuCharTrajectoryEvent",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TrajectoryId = table.Column<int>(type: "int", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CorrelationId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsReplayable = table.Column<bool>(type: "bit", nullable: false),
                    Flag = table.Column<bool>(type: "bit", nullable: false),
                    AddTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AdminRemark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NEUCHAR_NeuCharTrajectoryEvent", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NEUCHAR_NeuCharTrajectoryEvent_NEUCHAR_NeuCharTrajectory_TrajectoryId",
                        column: x => x.TrajectoryId,
                        principalTable: "NEUCHAR_NeuCharTrajectory",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NEUCHAR_NeuCharMemoryState_TenantId_UserId",
                table: "NEUCHAR_NeuCharMemoryState",
                columns: new[] { "TenantId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NEUCHAR_NeuCharMessage_SessionId",
                table: "NEUCHAR_NeuCharMessage",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_NEUCHAR_NeuCharSessionModule_SessionId",
                table: "NEUCHAR_NeuCharSessionModule",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_NEUCHAR_NeuCharSessionWorkflow_SessionId_WorkflowId",
                table: "NEUCHAR_NeuCharSessionWorkflow",
                columns: new[] { "SessionId", "WorkflowId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NEUCHAR_NeuCharTrajectory_SessionId_UserId_AddTime",
                table: "NEUCHAR_NeuCharTrajectory",
                columns: new[] { "SessionId", "UserId", "AddTime" });

            migrationBuilder.CreateIndex(
                name: "IX_NEUCHAR_NeuCharTrajectoryEvent_TrajectoryId_Sequence",
                table: "NEUCHAR_NeuCharTrajectoryEvent",
                columns: new[] { "TrajectoryId", "Sequence" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NEUCHAR_NeuCharMemoryState");

            migrationBuilder.DropTable(
                name: "NEUCHAR_NeuCharMessage");

            migrationBuilder.DropTable(
                name: "NEUCHAR_NeuCharSessionModule");

            migrationBuilder.DropTable(
                name: "NEUCHAR_NeuCharSessionWorkflow");

            migrationBuilder.DropTable(
                name: "NEUCHAR_NeuCharTrajectoryEvent");

            migrationBuilder.DropTable(
                name: "NEUCHAR_NeuCharTrajectory");

            migrationBuilder.DropTable(
                name: "NEUCHAR_NeuCharSession");
        }
    }
}
