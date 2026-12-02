using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Senparc.Xncf.AIKernel.Domain.Migrations.Migrations.PostgreSQL
{
    /// <inheritdoc />
    public partial class Add_FineTuningModelProposal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Senparc_AIKernel_AIFineTuningModelProposal",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProposalKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    OwnerId = table.Column<int>(type: "integer", nullable: false),
                    DatasetProposalId = table.Column<int>(type: "integer", nullable: false),
                    ChangeSetId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    WorkerAlias = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    JobExternalId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ArtifactExternalId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ArtifactFileId = table.Column<int>(type: "integer", nullable: true),
                    BaseModelId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    BaseModelFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ArtifactSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ModelAlias = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ModelId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Endpoint = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    AiPlatform = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ConfigModelType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ApprovalState = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    PublishState = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CapabilityProfileJson = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    ArtifactManifestJson = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    EvaluationSummaryJson = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    LastError = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    ApprovedByOwnerId = table.Column<int>(type: "integer", nullable: true),
                    ApprovedUtc = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    PublishedUtc = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    Flag = table.Column<bool>(type: "boolean", nullable: false),
                    AddTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TenantId = table.Column<int>(type: "integer", nullable: false),
                    AdminRemark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Senparc_AIKernel_AIFineTuningModelProposal", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Senparc_AIKernel_AIFineTuningModelProposal");
        }
    }
}
