using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.NeuCharWorkflow.Domain.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Add_WorkflowDesignerDraft : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NEUCHAR_WORKFLOW_NeuCharWorkflowDraft",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    WorkflowId = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    AdminUserId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    DraftRevision = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    BaseWorkflowRevision = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    GraphJson = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    TriggerType = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    TriggerConfigJson = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    AutoSaveMinutes = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Source = table.Column<string>(type: "NVARCHAR2(32)", maxLength: 32, nullable: false),
                    LastSavedAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NEUCHAR_WORKFLOW_NeuCharWorkflowDraft", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NEUCHAR_WORKFLOW_NeuCharWorkflowDraft_TenantId_AdminUserId_ExpiresAt",
                table: "NEUCHAR_WORKFLOW_NeuCharWorkflowDraft",
                columns: new[] { "TenantId", "AdminUserId", "ExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_NEUCHAR_WORKFLOW_NeuCharWorkflowDraft_TenantId_AdminUserId_WorkflowId_IsDeleted",
                table: "NEUCHAR_WORKFLOW_NeuCharWorkflowDraft",
                columns: new[] { "TenantId", "AdminUserId", "WorkflowId", "IsDeleted" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NEUCHAR_WORKFLOW_NeuCharWorkflowDraft");
        }
    }
}
