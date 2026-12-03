/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Microsoft365ConnectorTests.cs
    File description: Microsoft 365 connector action and local token-store tests

    Created by: Senparc - 20261203

----------------------------------------------------------------*/

using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Senparc.Xncf.Connectors.Domain.Services;

namespace Senparc.Xncf.Connectors.Tests;

[TestClass]
public class Microsoft365ConnectorTests
{
    [TestMethod]
    public void DescriptorProvidesReadActionsAndExplicitSendAction()
    {
        var connector = new Microsoft365Connector(null!);

        var descriptor = connector.Describe();

        Assert.AreEqual(Microsoft365Connector.ProviderKey, descriptor.Key);
        CollectionAssert.Contains(
            descriptor.Actions.Select(action => action.Key).ToArray(),
            Microsoft365Connector.ReadDailyBriefAction);
        CollectionAssert.Contains(
            descriptor.Actions.Select(action => action.Key).ToArray(),
            Microsoft365Connector.SendMailAction);
        Assert.IsTrue(Microsoft365Connector.IsSafeReadAction(Microsoft365Connector.ReadMailAction));
        Assert.IsFalse(Microsoft365Connector.IsSafeReadAction(Microsoft365Connector.SendMailAction));
    }

    [TestMethod]
    public async Task TokenStoreRoundTripsAndDeletesProtectedToken()
    {
        var root = Path.Combine(Path.GetTempPath(), "ncf-m365-token-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var store = new Microsoft365TokenStore(
                new TestHostEnvironment(root),
                DataProtectionProvider.Create(root));
            const string instanceId = "0123456789abcdef";
            const string tokenJson = """{"access_token":"secret","adminUserId":7}""";

            await store.WriteAsync(instanceId, tokenJson, CancellationToken.None);
            var stored = await store.ReadAsync(instanceId, CancellationToken.None);
            store.Delete(instanceId);

            Assert.AreEqual(tokenJson, stored);
            Assert.IsNull(await store.ReadAsync(instanceId, CancellationToken.None));
            var files = Directory.GetFiles(
                Path.Combine(root, "App_Data", "Connectors", "Microsoft365"));
            Assert.AreEqual(0, files.Length);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }
    }

    private sealed class TestHostEnvironment(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "Senparc.Xncf.Connectors.Tests";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new PhysicalFileProvider(root);
    }
}
