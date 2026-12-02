using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Senparc.Xncf.AIKernel.Domain.Migrations.Migrations.PostgreSQL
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
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProposalKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    OwnerId = table.Column<int>(type: "integer", nullable: false),
                    WorkspaceId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SourceRevision = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SourceSnapshotHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SchemaVersion = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ApprovalState = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ChangeSetId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SourceManifestJson = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    WarningsJson = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    LabelPolicy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RedactionPolicy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TrainingFileId = table.Column<int>(type: "integer", nullable: true),
                    EvaluationFileId = table.Column<int>(type: "integer", nullable: true),
                    TrainingRows = table.Column<int>(type: "integer", nullable: false),
                    EvaluationRows = table.Column<int>(type: "integer", nullable: false),
                    ExcludedRows = table.Column<int>(type: "integer", nullable: false),
                    TrainingSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EvaluationSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ContentSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ApprovedByOwnerId = table.Column<int>(type: "integer", nullable: true),
                    ApprovedUtc = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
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
