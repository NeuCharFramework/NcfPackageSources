using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.NeuCharWorkflow.Domain.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class Add_WorkflowProposalChangeSetId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ChangeSetId",
                table: "NEUCHAR_WORKFLOW_NeuCharWorkflowVersion",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_NEUCHAR_WORKFLOW_NeuCharWorkflowVersion_ChangeSetId",
                table: "NEUCHAR_WORKFLOW_NeuCharWorkflowVersion",
                column: "ChangeSetId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_NEUCHAR_WORKFLOW_NeuCharWorkflowVersion_ChangeSetId",
                table: "NEUCHAR_WORKFLOW_NeuCharWorkflowVersion");

            migrationBuilder.DropColumn(
                name: "ChangeSetId",
                table: "NEUCHAR_WORKFLOW_NeuCharWorkflowVersion");
        }
    }
}
