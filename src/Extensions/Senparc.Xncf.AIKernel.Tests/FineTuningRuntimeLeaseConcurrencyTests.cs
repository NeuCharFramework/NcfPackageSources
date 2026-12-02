using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Core.Models;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public sealed class FineTuningRuntimeLeaseConcurrencyTests
{
    [TestMethod]
    public async Task RuntimeDeploymentLease_AllowsOnlyOneConcurrentOwnerLease()
    {
        await using var keeper = new SqliteConnection(
            "Data Source=file:runtime-lease-concurrency?mode=memory&cache=shared");
        await keeper.OpenAsync();
        var options = new DbContextOptionsBuilder<AIKernelSenparcEntities_Sqlite>()
            .UseSqlite("Data Source=file:runtime-lease-concurrency?mode=memory&cache=shared")
            .Options;
        EntitySetKeys.TryLoadSetInfo(typeof(AIKernelSenparcEntities_Sqlite));

        int deploymentId;
        await using (var setup = CreateContext(options))
        {
            await setup.Database.EnsureCreatedAsync();
            var deployment = new AIFineTuningRuntimeDeployment(
                modelProposalId: 9,
                tenantId: 11,
                ownerId: 42,
                runtimeAlias: "runtime-primary",
                new FineTuningInferenceRuntimeDescriptor(
                    "runtime-1",
                    "http://127.0.0.1:8092/",
                    "model-1",
                    new string('a', 64),
                    Ready: true,
                    TrainingOnly: false,
                    SecretConfigured: true,
                    TenantAllowed: true));
            setup.AiFineTuningRuntimeDeployments.Add(deployment);
            await setup.SaveChangesAsync();
            deploymentId = deployment.Id;
        }

        await using var contextA = CreateContext(options);
        await using var contextB = CreateContext(options);
        var serviceA = CreateService(contextA);
        var serviceB = CreateService(contextB);

        var wrongTenantLease = await serviceB.TryAcquireLeaseAsync(
            22,
            42,
            deploymentId,
            "wrong-tenant",
            TimeSpan.FromMinutes(1));
        Assert.IsNull(wrongTenantLease);

        var acquisitions = await Task.WhenAll(
            serviceA.TryAcquireLeaseAsync(11, 42, deploymentId, "lease-a", TimeSpan.FromMinutes(1)),
            serviceB.TryAcquireLeaseAsync(11, 42, deploymentId, "lease-b", TimeSpan.FromMinutes(1)));

        Assert.AreEqual(1, acquisitions.Count(result => result != null));
        Assert.AreEqual(1, acquisitions.Count(result => result?.LeaseToken is "lease-a" or "lease-b"));
    }

    private static AIKernelSenparcEntities_Sqlite CreateContext(
        DbContextOptions<AIKernelSenparcEntities_Sqlite> options)
    {
        var context = new AIKernelSenparcEntities_Sqlite(options);
        context.SetMultiTenantEnable(false);
        return context;
    }

    private static FineTuningRuntimeRegistryService CreateService(
        AIKernelSenparcEntities_Sqlite context) =>
        new(
            new RepositoryBase<AIFineTuningRuntimeDeployment>(new TestDbData(context)),
            new ServiceCollection().BuildServiceProvider());

    private sealed class TestDbData(DbContext context) : NcfDbData
    {
        public override DbContext BaseDataContext => context;

        public override void CloseConnection()
        {
        }
    }
}
