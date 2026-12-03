using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Repository;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningModelProposalServiceTests
{
    [TestMethod]
    public async Task CreateAsyncRequiresApprovedDatasetInTheCurrentOwnerScope()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AIKernelSenparcEntities_Sqlite>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AIKernelSenparcEntities_Sqlite(options)
        {
            _enableMultiTenant = false
        };
        await context.Database.EnsureCreatedAsync();
        EntitySetKeys.TryLoadSetInfo(typeof(AIKernelSenparcEntities_Sqlite));
        var provider = new ServiceCollection().BuildServiceProvider();
        var data = new TestDbData(context);
        var datasets = new FineTuningDatasetProposalService(
            new RepositoryBase<AIFineTuningDatasetProposal>(data),
            provider);
        var service = new FineTuningModelProposalService(
            new RepositoryBase<AIFineTuningModelProposal>(data),
            provider,
            datasets,
            new AIModelService(null!, provider),
            new FineTuningModelPublishPolicy());

        var dataset = new AIFineTuningDatasetProposal(
            "dataset-1", 7, 42, "workspace-1", "revision-1", new string('a', 64),
            "messages-v1", "AwaitingApproval", "changeset-1", "{}", "[]",
            "user-approved", "redaction-v1", 11, 12, 10, 2, 0,
            new string('b', 64), new string('c', 64), new string('d', 64));
        dataset.Approve(43, DateTime.UtcNow);
        dataset.BindTrainingJob("cpu-lab", "base-model", "train-1", "eval-1", "job-1");
        context.AiFineTuningDatasetProposals.Add(dataset);
        await context.SaveChangesAsync();

        var proposal = CreateProposal(dataset.Id, ownerId: 42);
        var created = await service.CreateAsync(proposal);
        Assert.AreEqual("model-1", created.ModelId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.CreateAsync(CreateProposal(dataset.Id, ownerId: 99)));
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.CreateAsync(CreateProposal(dataset.Id, ownerId: 42, changeSetId: "wrong-change-set")));
    }

    private static AIFineTuningModelProposal CreateProposal(
        int datasetId,
        int ownerId,
        string changeSetId = "changeset-1") =>
        new(
            "model-proposal-" + ownerId,
            7,
            ownerId,
            datasetId,
            changeSetId,
            "cpu-lab",
            "job-1",
            "artifact-1",
            99,
            "base-model",
            new string('e', 64),
            new string('f', 64),
            "model-1",
            "model-1",
            "",
            "FastAPI",
            "Chat",
            """{"chat":true}""",
            """{"baseModelId":"base-model","baseModelFingerprint":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","runtimeKind":"lora"}""",
            "{}");

    private sealed class TestDbData(DbContext context) : NcfDbData
    {
        public override DbContext BaseDataContext => context;

        public override void CloseConnection()
        {
        }
    }
}
