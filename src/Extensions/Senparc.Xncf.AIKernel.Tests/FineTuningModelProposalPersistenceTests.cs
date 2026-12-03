using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningModelProposalPersistenceTests
{
    [TestMethod]
    public async Task ModelProposal_RoundTripsAndRequiresExplicitApproval()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AIKernelSenparcEntities_Sqlite>()
            .UseSqlite(connection)
            .Options;

        await using (var context = new AIKernelSenparcEntities_Sqlite(options) { _enableMultiTenant = false })
        {
            await context.Database.EnsureCreatedAsync();
            var dataset = new AIFineTuningDatasetProposal(
                "dataset-proposal",
                7, 42, "workspace-1", "revision-3", new string('a', 64),
                "messages-v1", "AwaitingApproval", "changeset-1", "{}", "[]",
                "user-approved", "default-v1", 11, 12, 8, 2, 0,
                new string('b', 64), new string('c', 64), new string('d', 64));
            Assert.ThrowsException<InvalidOperationException>(
                () => dataset.Approve(42, DateTime.UtcNow));
            dataset.Approve(43, DateTime.UtcNow);
            context.AiFineTuningDatasetProposals.Add(dataset);
            await context.SaveChangesAsync();

            var model = new AIFineTuningModelProposal(
                "model-proposal",
                7, 42, dataset.Id, "changeset-2", "cpu-lab", "job-1", "artifact-1",
                13, "base-model", new string('e', 64), new string('f', 64),
                "workspace-model", "workspace-model", "http://127.0.0.1:8091",
                "local-worker", "Chat", "{}", """{"baseModelId":"base-model"}""", "{}");
            context.AiFineTuningModelProposals.Add(model);
            await context.SaveChangesAsync();
        }

        await using (var context = new AIKernelSenparcEntities_Sqlite(options) { _enableMultiTenant = false })
        {
            var model = await context.AiFineTuningModelProposals.SingleAsync();
            Assert.AreEqual("AwaitingApproval", model.ApprovalState);
            Assert.AreEqual("Draft", model.PublishState);
            Assert.ThrowsException<InvalidOperationException>(
                () => model.Approve(42, DateTime.UtcNow));
            model.Approve(43, DateTime.UtcNow);
            await context.SaveChangesAsync();
        }

        await using (var context = new AIKernelSenparcEntities_Sqlite(options) { _enableMultiTenant = false })
        {
            var model = await context.AiFineTuningModelProposals.SingleAsync();
            Assert.AreEqual("Approved", model.ApprovalState);
            Assert.AreEqual("base-model", model.BaseModelId);
            Assert.AreEqual(13, model.ArtifactFileId);
            model.AttachAIModelDraft(14, previousAIModelId: 6, previousAIModelWasVisible: true);
            await context.SaveChangesAsync();
        }

        await using (var context = new AIKernelSenparcEntities_Sqlite(options) { _enableMultiTenant = false })
        {
            var model = await context.AiFineTuningModelProposals.SingleAsync();
            Assert.AreEqual(14, model.AIModelId);
            Assert.AreEqual(6, model.PreviousAIModelId);
            Assert.IsTrue(model.PreviousAIModelWasVisible);
        }
    }
}
