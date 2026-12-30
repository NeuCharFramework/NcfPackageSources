using Senparc.Xncf.Connectors.Abstractions;
using Senparc.Xncf.Connectors.OHS.Local;

namespace Senparc.Xncf.Connectors.Tests;

[TestClass]
public class ConnectorActionOptionsTests
{
    [TestMethod]
    public async Task LoadDataKeepsDuplicateActionKeysAndTheirOwningInstances()
    {
        var first = new ConfiguredConnector
        {
            InstanceId = "connector-a",
            Name = "Connector A",
            ConnectorKey = "provider-a",
            ConnectorName = "Provider A",
            Description = string.Empty,
            Actions =
            [
                CreateAction("shared"),
                CreateAction("only-a")
            ]
        };
        var second = new ConfiguredConnector
        {
            InstanceId = "connector-b",
            Name = "Connector B",
            ConnectorKey = "provider-b",
            ConnectorName = "Provider B",
            Description = string.Empty,
            Actions =
            [
                CreateAction("shared"),
                CreateAction("only-b")
            ]
        };

        var request = new InvokeConnectorRequest();
        await request.LoadData(new SingleServiceProvider(new StubConnectorGateway(first, second)));

        Assert.AreEqual(4, request.ActionOptions.Items.Count);
        Assert.AreEqual(2, request.ActionOptions.Items.Count(item => item.Value == "shared"));

        var sharedOptions = request.ActionOptions.Items
            .Where(item => item.Value == "shared")
            .ToList();
        var metadata = sharedOptions
            .Select(item => item.BindData)
            .OfType<ConnectorActionSelectionMetadata>()
            .ToList();

        CollectionAssert.AreEquivalent(
            new[] { "connector-a", "connector-b" },
            metadata.Select(item => item.InstanceId).ToArray());
        CollectionAssert.AreEquivalent(
            new[] { "Connector A · Provider A / shared", "Connector B · Provider B / shared" },
            sharedOptions.Select(item => item.Text).ToArray());
    }

    private static ConnectorActionDescriptor CreateAction(string key) =>
        new()
        {
            Key = key,
            Name = key,
            Description = string.Empty
        };

    private sealed class StubConnectorGateway : IConnectorGateway
    {
        private readonly IReadOnlyList<ConfiguredConnector> _connectors;

        public StubConnectorGateway(params ConfiguredConnector[] connectors)
        {
            _connectors = connectors;
        }

        public Task<IReadOnlyList<ConnectorDescriptor>> ListCatalogAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ConnectorDescriptor>>([]);

        public Task<IReadOnlyList<ConfiguredConnector>> ListEnabledAsync(CancellationToken cancellationToken) =>
            Task.FromResult(_connectors);

        public Task<ConnectorInvocationResult> InvokeAsync(
            string instanceId,
            string actionKey,
            IReadOnlyDictionary<string, string?> arguments,
            CancellationToken cancellationToken) =>
            Task.FromResult(ConnectorInvocationResult.Ok(string.Empty));
    }

    private sealed class SingleServiceProvider : IServiceProvider
    {
        private readonly IConnectorGateway _gateway;

        public SingleServiceProvider(IConnectorGateway gateway)
        {
            _gateway = gateway;
        }

        public object? GetService(Type serviceType) =>
            serviceType == typeof(IConnectorGateway) ? _gateway : null;
    }
}
