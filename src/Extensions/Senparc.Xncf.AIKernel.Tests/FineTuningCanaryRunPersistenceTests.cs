using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningCanaryRunPersistenceTests
{
    [TestMethod]
    public async Task CanaryRun_RoundTripsOwnerRuntimeAndCompletionEvidence()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AIKernelSenparcEntities_Sqlite>()
            .UseSqlite(connection)
            .Options;

        await using (var context = new AIKernelSenparcEntities_Sqlite(options) { _enableMultiTenant = false })
        {
            await context.Database.EnsureCreatedAsync();
            var run = new AIFineTuningCanaryRun(
                modelProposalId: 9,
                tenantId: 7,
                ownerId: 42,
                runtimeId: "runtime-1",
                modelId: "model-1",
                baseModelFingerprint: new string('a', 64),
                startedUtc: DateTime.UtcNow);
            run.Complete(true, 1, 1, 0, 24, DateTime.UtcNow);
            context.AiFineTuningCanaryRuns.Add(run);
            await context.SaveChangesAsync();
        }

        await using (var context = new AIKernelSenparcEntities_Sqlite(options) { _enableMultiTenant = false })
        {
            var run = await context.AiFineTuningCanaryRuns.SingleAsync();
            Assert.AreEqual(7, run.TenantId);
            Assert.AreEqual(42, run.OwnerId);
            Assert.AreEqual("runtime-1", run.RuntimeId);
            Assert.AreEqual("Succeeded", run.State);
            Assert.AreEqual(1, run.SuccessCount);
            Assert.AreEqual(24, run.MaxResponseMilliseconds);
        }
    }
}
