using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Senparc.Xncf.AIKernel.Domain.Migrations.Dm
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
                    Id = table.Column<int>(type: "INT", nullable: false)
                        .Annotation("Dm:Identity", "1, 1"),
                    ProposalKey = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    OwnerId = table.Column<int>(type: "INT", nullable: false),
                    DatasetProposalId = table.Column<int>(type: "INT", nullable: false),
                    ChangeSetId = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    WorkerAlias = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    JobExternalId = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    ArtifactExternalId = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    ArtifactFileId = table.Column<int>(type: "INT", nullable: true),
                    BaseModelId = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    BaseModelFingerprint = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    ArtifactSha256 = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    ModelAlias = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false),
                    ModelId = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    Endpoint = table.Column<string>(type: "NVARCHAR2(250)", maxLength: 250, nullable: false),
                    AiPlatform = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ConfigModelType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    ApprovalState = table.Column<string>(type: "NVARCHAR2(32)", maxLength: 32, nullable: false),
                    PublishState = table.Column<string>(type: "NVARCHAR2(32)", maxLength: 32, nullable: false),
                    CapabilityProfileJson = table.Column<string>(type: "NVARCHAR2(8000)", maxLength: 8000, nullable: false),
                    ArtifactManifestJson = table.Column<string>(type: "NVARCHAR2(12000)", maxLength: 12000, nullable: false),
                    EvaluationSummaryJson = table.Column<string>(type: "NVARCHAR2(8000)", maxLength: 8000, nullable: false),
                    LastError = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: false),
                    ApprovedByOwnerId = table.Column<int>(type: "INT", nullable: true),
                    ApprovedUtc = table.Column<DateTime>(type: "TIMESTAMP", nullable: true),
                    PublishedUtc = table.Column<DateTime>(type: "TIMESTAMP", nullable: true),
                    Flag = table.Column<bool>(type: "BIT", nullable: false),
                    AddTime = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    LastUpdateTime = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    TenantId = table.Column<int>(type: "INT", nullable: false),
                    AdminRemark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true),
                    Remark = table.Column<string>(type: "NVARCHAR2(300)", maxLength: 300, nullable: true)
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
