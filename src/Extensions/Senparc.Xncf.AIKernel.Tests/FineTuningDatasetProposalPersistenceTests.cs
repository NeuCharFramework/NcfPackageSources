using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningDatasetProposalPersistenceTests
{
    [TestMethod]
    public async Task Proposal_RoundTripsWithTenantOwnerAndApprovalMetadata()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AIKernelSenparcEntities_Sqlite>()
            .UseSqlite(connection)
            .Options;

        await using (var context = new AIKernelSenparcEntities_Sqlite(options) { _enableMultiTenant = false })
        {
            await context.Database.EnsureCreatedAsync();
            var proposal = new AIFineTuningDatasetProposal(
                "proposal-1",
                tenantId: 7,
                ownerId: 42,
                workspaceId: "workspace-1",
                sourceRevision: "revision-3",
                sourceSnapshotHash: new string('a', 64),
                schemaVersion: "messages-v1",
                approvalState: "AwaitingApproval",
                changeSetId: "changeset-1",
                sourceManifestJson: """{"files":1}""",
                warningsJson: "[]",
                labelPolicy: "user-approved",
                redactionPolicy: "default-v1",
                trainingFileId: 11,
                evaluationFileId: 12,
                trainingRows: 8,
                evaluationRows: 2,
                excludedRows: 1,
                trainingSha256: new string('b', 64),
                evaluationSha256: new string('c', 64),
                contentSha256: new string('d', 64));
            context.AiFineTuningDatasetProposals.Add(proposal);
            await context.SaveChangesAsync();
        }

        await using (var context = new AIKernelSenparcEntities_Sqlite(options) { _enableMultiTenant = false })
        {
            var proposal = await context.AiFineTuningDatasetProposals.SingleAsync();
            Assert.AreEqual(7, proposal.TenantId);
            Assert.AreEqual(42, proposal.OwnerId);
            Assert.AreEqual("workspace-1", proposal.WorkspaceId);
            Assert.AreEqual("AwaitingApproval", proposal.ApprovalState);
            // Approval must come from an independent reviewer, never the dataset owner.
            proposal.Approve(43, DateTime.UtcNow);
            await context.SaveChangesAsync();
        }

        await using (var context = new AIKernelSenparcEntities_Sqlite(options) { _enableMultiTenant = false })
        {
            var proposal = await context.AiFineTuningDatasetProposals.SingleAsync();
            Assert.AreEqual("Approved", proposal.ApprovalState);
            Assert.AreEqual(43, proposal.ApprovedByOwnerId);
            Assert.IsNotNull(proposal.ApprovedUtc);
        }
    }
}
