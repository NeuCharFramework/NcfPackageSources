using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.AIKernel.Domain.Migrations.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Add_FineTuningDatasetProposal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "CapabilityProfileJson",
                table: "Senparc_AIKernel_AIModel",
                type: "NCLOB",
                maxLength: 8000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "NVARCHAR2(8000)",
                oldMaxLength: 8000,
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "Senparc_AIKernel_AIFineTuningDatasetProposal",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    ProposalKey = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    OwnerId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    WorkspaceId = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    SourceRevision = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: false),
                    SourceSnapshotHash = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    SchemaVersion = table.Column<string>(type: "NVARCHAR2(32)", maxLength: 32, nullable: false),
                    ApprovalState = table.Column<string>(type: "NVARCHAR2(32)", maxLength: 32, nullable: false),
                    ChangeSetId = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    SourceManifestJson = table.Column<string>(type: "NCLOB", maxLength: 12000, nullable: false),
                    WarningsJson = table.Column<string>(type: "NCLOB", maxLength: 8000, nullable: false),
                    LabelPolicy = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    RedactionPolicy = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    TrainingFileId = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    EvaluationFileId = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    TrainingRows = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    EvaluationRows = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ExcludedRows = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    TrainingSha256 = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    EvaluationSha256 = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    ContentSha256 = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    ApprovedByOwnerId = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    ApprovedUtc = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Flag = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    TenantId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Senparc_AIKernel_AIFineTuningDatasetProposal", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Senparc_AIKernel_AIFineTuningDatasetProposal");

            migrationBuilder.AlterColumn<string>(
                name: "CapabilityProfileJson",
                table: "Senparc_AIKernel_AIModel",
                type: "NVARCHAR2(8000)",
                maxLength: 8000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "NCLOB",
                oldMaxLength: 8000,
                oldNullable: true);
        }
    }
}
