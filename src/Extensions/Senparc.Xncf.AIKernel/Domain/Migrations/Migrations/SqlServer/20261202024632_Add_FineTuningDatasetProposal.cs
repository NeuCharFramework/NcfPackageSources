using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.AIKernel.Domain.Migrations.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class Add_FineTuningDatasetProposal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Senparc_AIKernel_AIFineTuningDatasetProposal",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProposalKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    OwnerId = table.Column<int>(type: "int", nullable: false),
                    WorkspaceId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SourceRevision = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    SourceSnapshotHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    SchemaVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ApprovalState = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ChangeSetId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SourceManifestJson = table.Column<string>(type: "nvarchar(max)", maxLength: 12000, nullable: false),
                    WarningsJson = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    LabelPolicy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RedactionPolicy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TrainingFileId = table.Column<int>(type: "int", nullable: true),
                    EvaluationFileId = table.Column<int>(type: "int", nullable: true),
                    TrainingRows = table.Column<int>(type: "int", nullable: false),
                    EvaluationRows = table.Column<int>(type: "int", nullable: false),
                    ExcludedRows = table.Column<int>(type: "int", nullable: false),
                    TrainingSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    EvaluationSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ContentSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ApprovedByOwnerId = table.Column<int>(type: "int", nullable: true),
                    ApprovedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Flag = table.Column<bool>(type: "bit", nullable: false),
                    AddTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AdminRemark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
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
        }
    }
}
