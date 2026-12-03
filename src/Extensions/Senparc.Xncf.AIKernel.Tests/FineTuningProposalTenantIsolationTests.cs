using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Ncf.Repository;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningProposalTenantIsolationTests
{
    [TestMethod]
    public async Task DatasetAndModelProposals_UseTheCurrentTenantFilterBeforeOwnerFiltering()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AIKernelSenparcEntities_Sqlite>()
            .UseSqlite(connection)
            .Options;

        EntitySetKeys.TryLoadSetInfo(typeof(AIKernelSenparcEntities_Sqlite));

        // Build the same EF model first in single-tenant mode. The test must
        // catch model-cache contamination rather than depend on test ordering.
        await using (var context = CreateContext(options, 0, multiTenantEnabled: false))
        {
            await context.Database.EnsureCreatedAsync();
        }

        await using (var context = CreateContext(options, 11))
        {
            await context.Database.EnsureCreatedAsync();
            context.AiFineTuningDatasetProposals.Add(CreateProposal(11, "tenant-11"));
            context.AiFineTuningModelProposals.Add(CreateModelProposal(11, "model-tenant-11"));
            await context.SaveChangesAsync();
        }

        await using (var context = CreateContext(options, 22))
        {
            context.AiFineTuningDatasetProposals.Add(CreateProposal(22, "tenant-22"));
            context.AiFineTuningModelProposals.Add(CreateModelProposal(22, "model-tenant-22"));
            await context.SaveChangesAsync();
        }

        await using (var tenant11 = CreateContext(options, 11))
        {
            var service = CreateService(tenant11);
            var visible = await service.GetOwnedListAsync(ownerId: 42);
            Assert.AreEqual(1, visible.Count);
            Assert.AreEqual("tenant-11", visible.Single().ProposalKey);
            var models = await tenant11.AiFineTuningModelProposals
                .Where(item => item.OwnerId == 42)
                .ToListAsync();
            Assert.AreEqual(1, models.Count);
            Assert.AreEqual("model-tenant-11", models.Single().ProposalKey);
        }

        await using (var tenant22 = CreateContext(options, 22))
        {
            var service = CreateService(tenant22);
            var visible = await service.GetOwnedListAsync(ownerId: 42);
            Assert.AreEqual(1, visible.Count);
            Assert.AreEqual("tenant-22", visible.Single().ProposalKey);
            var models = await tenant22.AiFineTuningModelProposals
                .Where(item => item.OwnerId == 42)
                .ToListAsync();
            Assert.AreEqual(1, models.Count);
            Assert.AreEqual("model-tenant-22", models.Single().ProposalKey);
        }
    }

    private static FineTuningDatasetProposalService CreateService(
        AIKernelSenparcEntities_Sqlite context)
    {
        var data = new TestDbData(context);
        return new FineTuningDatasetProposalService(
            new RepositoryBase<AIFineTuningDatasetProposal>(data),
            new ServiceCollection().BuildServiceProvider());
    }

    private static AIKernelSenparcEntities_Sqlite CreateContext(
        DbContextOptions<AIKernelSenparcEntities_Sqlite> options,
        int tenantId,
        bool multiTenantEnabled = true)
    {
        var context = new AIKernelSenparcEntities_Sqlite(options);
        context.SetMultiTenantEnable(multiTenantEnabled);
        if (!multiTenantEnabled)
        {
            return context;
        }

        context.TenantInfo = new RequestTenantInfo
        {
            Id = tenantId,
            TenantKey = $"tenant-{tenantId}"
        };
        context.TenantInfo.TryMatch(true);
        return context;
    }

    private static AIFineTuningDatasetProposal CreateProposal(
        int tenantId,
        string proposalKey) =>
        new(
            proposalKey,
            tenantId,
            ownerId: 42,
            workspaceId: "workspace-1",
            sourceRevision: "revision-1",
            sourceSnapshotHash: new string('a', 64),
            schemaVersion: "messages-v1",
            approvalState: "AwaitingApproval",
            changeSetId: "changeset-1",
            sourceManifestJson: "{}",
            warningsJson: "[]",
            labelPolicy: "user-approved",
            redactionPolicy: "default-v1",
            trainingFileId: 11,
            evaluationFileId: 12,
            trainingRows: 8,
            evaluationRows: 2,
            excludedRows: 0,
            trainingSha256: new string('b', 64),
            evaluationSha256: new string('c', 64),
            contentSha256: new string('d', 64));

    private static AIFineTuningModelProposal CreateModelProposal(
        int tenantId,
        string proposalKey) =>
        new(
            proposalKey,
            tenantId,
            ownerId: 42,
            datasetProposalId: 1,
            changeSetId: "changeset-1",
            workerAlias: "cpu-lab",
            jobExternalId: "job-1",
            artifactExternalId: "artifact-1",
            artifactFileId: 13,
            baseModelId: "base-model",
            baseModelFingerprint: new string('e', 64),
            artifactSha256: new string('f', 64),
            modelAlias: "model-alias",
            modelId: "model-id",
            endpoint: "",
            aiPlatform: "FastAPI",
            configModelType: "Chat",
            capabilityProfileJson: """{"chat":true}""",
            artifactManifestJson: """{"baseModelId":"base-model"}""",
            evaluationSummaryJson: "{}");

    private sealed class TestDbData(DbContext context) : NcfDbData
    {
        public override DbContext BaseDataContext => context;

        public override void CloseConnection()
        {
        }
    }
}
