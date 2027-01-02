/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: CodeBuddyConnectorTests.cs
    File description: CodeBuddy Code connector metadata regression tests

    Created by: Senparc - 20261222

----------------------------------------------------------------*/

using Senparc.Xncf.WorkBuddy.Domain.Services;
using Senparc.Xncf.Connectors.Abstractions;

namespace Senparc.Xncf.Connectors.Tests;

[TestClass]
public class CodeBuddyConnectorTests
{
    [TestMethod]
    public void DescriptorUsesCodeBuddyCodeIdentityAndLocalApiActions()
    {
        var connector = new CodeBuddyConnector(new WorkBuddyRunService());

        var descriptor = connector.Describe();

        Assert.AreEqual(CodeBuddyConnector.ProviderKey, descriptor.Key);
        Assert.AreEqual("codebuddy", descriptor.Key);
        Assert.AreEqual("CodeBuddy Code", descriptor.Name);
        StringAssert.Contains(descriptor.Description, "CodeBuddy Code");
        CollectionAssert.DoesNotContain(
            descriptor.Actions.Select(action => action.Description).ToArray(),
            "Start a bounded WorkBuddy task.");
        CollectionAssert.Contains(
            descriptor.Actions.Select(action => action.Key).ToArray(),
            "run-task");
        Assert.AreEqual(
            ConnectorFieldKind.Secret,
            descriptor.Fields.Single(field => field.Key == "bearerToken").Kind);
    }

    [TestMethod]
    public void LegacyProviderKeyIsExplicitlyKeptForExistingConfigurations()
    {
        Assert.AreEqual("workbuddy", CodeBuddyConnector.LegacyProviderKey);
        Assert.AreNotEqual(CodeBuddyConnector.ProviderKey, CodeBuddyConnector.LegacyProviderKey);
        Assert.IsTrue(CodeBuddyConnector.IsLegacyConfiguration(
            new Dictionary<string, string> { ["baseAddress"] = "http://127.0.0.1:8080" }));
        Assert.IsFalse(CodeBuddyConnector.IsLegacyConfiguration(
            new Dictionary<string, string> { ["enterpriseId"] = "enterprise", ["agentId"] = "agent" }));
    }
}
