using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.AIKernel.Domain.Migrations.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Add_FineTuningProposalTrainingBinding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BaseModelId",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal",
                type: "NVARCHAR2(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "EvaluationDatasetExternalId",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal",
                type: "NVARCHAR2(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "JobExternalId",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal",
                type: "NVARCHAR2(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "LastError",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal",
                type: "NVARCHAR2(2000)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TrainingDatasetExternalId",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal",
                type: "NVARCHAR2(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TrainingState",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal",
                type: "NVARCHAR2(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "WorkerAlias",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal",
                type: "NVARCHAR2(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BaseModelId",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal");

            migrationBuilder.DropColumn(
                name: "EvaluationDatasetExternalId",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal");

            migrationBuilder.DropColumn(
                name: "JobExternalId",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal");

            migrationBuilder.DropColumn(
                name: "LastError",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal");

            migrationBuilder.DropColumn(
                name: "TrainingDatasetExternalId",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal");

            migrationBuilder.DropColumn(
                name: "TrainingState",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal");

            migrationBuilder.DropColumn(
                name: "WorkerAlias",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal");
        }
    }
}
