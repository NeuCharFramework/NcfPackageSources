using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.AIKernel.Domain.Migrations.Migrations.MySql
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
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "EvaluationDatasetExternalId",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "JobExternalId",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "LastError",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal",
                type: "longtext",
                nullable: false)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TrainingDatasetExternalId",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal",
                type: "varchar(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "TrainingState",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "WorkerAlias",
                table: "Senparc_AIKernel_AIFineTuningDatasetProposal",
                type: "varchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");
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
