using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;
using System;
using System.Linq;

namespace Senparc.Xncf.NeuCharChat.Tests.Domain.Models;

[TestClass]
public class NeuCharChatSessionModuleTests
{
    [TestMethod]
    public void FunctionSelection_DefaultsToAllAndSupportsExplicitEmptySelection()
    {
        var module = new NeuCharChatSessionModule(
            1,
            "module-uid",
            "Module",
            "1.0.0");

        Assert.IsNull(module.GetSelectedFunctionKeys());

        module.SetSelectedFunctionKeys(new[] { "function-a", "function-a", "function-b" });
        CollectionAssert.AreEquivalent(
            new[] { "function-a", "function-b" },
            module.GetSelectedFunctionKeys().ToArray());

        module.SetSelectedFunctionKeys(Array.Empty<string>());
        Assert.IsNotNull(module.GetSelectedFunctionKeys());
        Assert.AreEqual(0, module.GetSelectedFunctionKeys().Count);
    }

    [TestMethod]
    public void ConnectorSelection_DefaultsToUnrestrictedAndNormalizesExplicitIds()
    {
        var session = new NeuCharChatSession("Chat", 7);

        Assert.IsNull(session.GetConnectorInstanceIds());

        session.SetConnectorInstanceIds(new[] { "connector-a", "connector-a", "connector-b" });
        CollectionAssert.AreEquivalent(
            new[] { "connector-a", "connector-b" },
            session.GetConnectorInstanceIds().ToArray());

        session.SetConnectorInstanceIds(Array.Empty<string>());
        Assert.IsNotNull(session.GetConnectorInstanceIds());
        Assert.AreEqual(0, session.GetConnectorInstanceIds().Count);
    }
}
