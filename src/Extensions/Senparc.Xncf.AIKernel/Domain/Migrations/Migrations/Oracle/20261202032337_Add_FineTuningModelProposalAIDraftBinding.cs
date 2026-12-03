using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.AIKernel.Domain.Migrations.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Add_FineTuningModelProposalAIDraftBinding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AIModelId",
                table: "Senparc_AIKernel_AIFineTuningModelProposal",
                type: "NUMBER(10)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PreviousAIModelId",
                table: "Senparc_AIKernel_AIFineTuningModelProposal",
                type: "NUMBER(10)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AIModelId",
                table: "Senparc_AIKernel_AIFineTuningModelProposal");

            migrationBuilder.DropColumn(
                name: "PreviousAIModelId",
                table: "Senparc_AIKernel_AIFineTuningModelProposal");
        }
    }
}
