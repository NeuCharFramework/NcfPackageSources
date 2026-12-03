using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Senparc.Xncf.NeuCharChat.Domain.Migrations.PostgreSQL
{
    /// <inheritdoc />
    public partial class Add_NeuCharChat_Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NEUCHARCHAT_NeuCharChatMemoryState",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    Revision = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Payload = table.Column<byte[]>(type: "bytea", nullable: false),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NEUCHARCHAT_NeuCharChatMemoryState", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NEUCHARCHAT_NeuCharChatSession",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    LastMessageTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    WorkspaceId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    WorkspaceWriteEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    WorkspaceCliEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: true),
                    HasUnread = table.Column<bool>(type: "boolean", nullable: false),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NEUCHARCHAT_NeuCharChatSession", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NEUCHARCHAT_NeuCharChatMessage",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SessionId = table.Column<int>(type: "integer", nullable: false),
                    RoleType = table.Column<int>(type: "integer", nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    AttachmentsJson = table.Column<string>(type: "text", nullable: true),
                    PromptReferencesJson = table.Column<string>(type: "text", nullable: true),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    UserFeedback = table.Column<int>(type: "integer", nullable: false),
                    ModelIdentifier = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TrajectoryId = table.Column<int>(type: "integer", nullable: true),
                    TrajectorySequence = table.Column<int>(type: "integer", nullable: true),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NEUCHARCHAT_NeuCharChatMessage", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NEUCHARCHAT_NeuCharChatMessage_NEUCHARCHAT_NeuCharChatSession_SessionId",
                        column: x => x.SessionId,
                        principalTable: "NEUCHARCHAT_NeuCharChatSession",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NEUCHARCHAT_NeuCharChatSessionModule",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SessionId = table.Column<int>(type: "integer", nullable: false),
                    XncfModuleUid = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ModuleName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ModuleVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AddedTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NEUCHARCHAT_NeuCharChatSessionModule", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NEUCHARCHAT_NeuCharChatSessionModule_NEUCHARCHAT_NeuCharChatSession_Session~",
                        column: x => x.SessionId,
                        principalTable: "NEUCHARCHAT_NeuCharChatSession",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NEUCHARCHAT_NeuCharChatSessionWorkflow",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SessionId = table.Column<int>(type: "integer", nullable: false),
                    WorkflowId = table.Column<int>(type: "integer", nullable: false),
                    WorkflowName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    WorkflowDescription = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    AddedTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NEUCHARCHAT_NeuCharChatSessionWorkflow", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NEUCHARCHAT_NeuCharChatSessionWorkflow_NEUCHARCHAT_NeuCharChatSession_Sessi~",
                        column: x => x.SessionId,
                        principalTable: "NEUCHARCHAT_NeuCharChatSession",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NEUCHARCHAT_NeuCharChatTrajectory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SessionId = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    ParentTrajectoryId = table.Column<int>(type: "integer", nullable: true),
                    ForkFromSequence = table.Column<int>(type: "integer", nullable: true),
                    Title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Mode = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    FinishedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastSequence = table.Column<int>(type: "integer", nullable: false),
                    ModelIdentifier = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SessionStateJson = table.Column<string>(type: "TEXT", nullable: true),
                    LastError = table.Column<string>(type: "TEXT", nullable: true),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NEUCHARCHAT_NeuCharChatTrajectory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NEUCHARCHAT_NeuCharChatTrajectory_NEUCHARCHAT_NeuCharChatSession_SessionId",
                        column: x => x.SessionId,
                        principalTable: "NEUCHARCHAT_NeuCharChatSession",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NEUCHARCHAT_NeuCharChatTrajectoryEvent",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TrajectoryId = table.Column<int>(type: "integer", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    EventType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Content = table.Column<string>(type: "TEXT", nullable: true),
                    PayloadJson = table.Column<string>(type: "TEXT", nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CorrelationId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    IsReplayable = table.Column<bool>(type: "boolean", nullable: false),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NEUCHARCHAT_NeuCharChatTrajectoryEvent", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NEUCHARCHAT_NeuCharChatTrajectoryEvent_NEUCHARCHAT_NeuCharChatTrajectory_Tr~",
                        column: x => x.TrajectoryId,
                        principalTable: "NEUCHARCHAT_NeuCharChatTrajectory",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NEUCHARCHAT_NeuCharChatMemoryState_TenantId_UserId",
                table: "NEUCHARCHAT_NeuCharChatMemoryState",
                columns: new[] { "TenantId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NEUCHARCHAT_NeuCharChatMessage_SessionId",
                table: "NEUCHARCHAT_NeuCharChatMessage",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_NEUCHARCHAT_NeuCharChatSessionModule_SessionId",
                table: "NEUCHARCHAT_NeuCharChatSessionModule",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_NEUCHARCHAT_NeuCharChatSessionWorkflow_SessionId_WorkflowId",
                table: "NEUCHARCHAT_NeuCharChatSessionWorkflow",
                columns: new[] { "SessionId", "WorkflowId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NEUCHARCHAT_NeuCharChatTrajectory_SessionId_UserId_AddTime",
                table: "NEUCHARCHAT_NeuCharChatTrajectory",
                columns: new[] { "SessionId", "UserId", "AddTime" });

            migrationBuilder.CreateIndex(
                name: "IX_NEUCHARCHAT_NeuCharChatTrajectoryEvent_TrajectoryId_Sequence",
                table: "NEUCHARCHAT_NeuCharChatTrajectoryEvent",
                columns: new[] { "TrajectoryId", "Sequence" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NEUCHARCHAT_NeuCharChatMemoryState");

            migrationBuilder.DropTable(
                name: "NEUCHARCHAT_NeuCharChatMessage");

            migrationBuilder.DropTable(
                name: "NEUCHARCHAT_NeuCharChatSessionModule");

            migrationBuilder.DropTable(
                name: "NEUCHARCHAT_NeuCharChatSessionWorkflow");

            migrationBuilder.DropTable(
                name: "NEUCHARCHAT_NeuCharChatTrajectoryEvent");

            migrationBuilder.DropTable(
                name: "NEUCHARCHAT_NeuCharChatTrajectory");

            migrationBuilder.DropTable(
                name: "NEUCHARCHAT_NeuCharChatSession");
        }
    }
}
