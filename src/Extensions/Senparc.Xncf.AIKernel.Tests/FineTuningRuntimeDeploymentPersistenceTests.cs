using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningRuntimeDeploymentPersistenceTests
{
    [TestMethod]
    public async Task RuntimeDeployment_RoundTripsProbeCanaryAndPublishState()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AIKernelSenparcEntities_Sqlite>()
            .UseSqlite(connection)
            .Options;

        await using (var context = new AIKernelSenparcEntities_Sqlite(options) { _enableMultiTenant = false })
        {
            await context.Database.EnsureCreatedAsync();
            var runtime = new FineTuningInferenceRuntimeDescriptor(
                "runtime-1",
                "http://127.0.0.1:8092/",
                "model-1",
                new string('a', 64),
                Ready: true,
                TrainingOnly: false,
                SecretConfigured: true,
                TenantAllowed: true);
            var deployment = new AIFineTuningRuntimeDeployment(
                9, 7, 42, "inference-primary", runtime);
            deployment.RecordCanary(true);
            deployment.MarkPublished();
            context.AiFineTuningRuntimeDeployments.Add(deployment);
            await context.SaveChangesAsync();
        }

        await using (var context = new AIKernelSenparcEntities_Sqlite(options) { _enableMultiTenant = false })
        {
            var deployment = await context.AiFineTuningRuntimeDeployments.SingleAsync();
            Assert.AreEqual(7, deployment.TenantId);
            Assert.AreEqual(42, deployment.OwnerId);
            Assert.AreEqual("inference-primary", deployment.RuntimeAlias);
            Assert.AreEqual("Published", deployment.State);
            Assert.IsNotNull(deployment.LastCanaryUtc);
            Assert.IsNotNull(deployment.PublishedUtc);
            deployment.MarkReconciliationRequired("test-mismatch");
            await context.SaveChangesAsync();
        }

        await using (var context = new AIKernelSenparcEntities_Sqlite(options) { _enableMultiTenant = false })
        {
            var deployment = await context.AiFineTuningRuntimeDeployments.SingleAsync();
            Assert.AreEqual("ReconciliationRequired", deployment.State);
            Assert.AreEqual("test-mismatch", deployment.LastErrorCode);
        }
    }
}
