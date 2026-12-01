using Senparc.Ncf.Shared.Abstractions.Security;
using Senparc.Xncf.AgentsManager.Domain.Services;

namespace Senparc.Xncf.AgentsManagerTests.Application;

[TestClass]
public class ChatTaskCapabilityPolicyTests
{
    [TestMethod]
    public async Task Evaluator_AllowsOwnerScopedStreamRead()
    {
        var context = CapabilityContext.Create(
            tenantId: 11,
            tenantKey: "tenant-a",
            actorType: CapabilityActorType.User,
            actorId: "42",
            ownerId: 42,
            sessionId: null,
            workspaceId: null,
            moduleUid: "Senparc.Xncf.AgentsManager",
            pivotUid: null,
            capabilityKey: ChatTaskCapabilityPolicyEvaluator.StreamReadCapability,
            action: CapabilityAction.Read,
            channel: CapabilityChannel.Api,
            objectId: "7");

        var decision = await new ChatTaskCapabilityPolicyEvaluator().EvaluateAsync(context);

        Assert.IsTrue(decision.Allowed);
        Assert.AreEqual("agent.task.stream.allowed", decision.DecisionCode);
    }

    [TestMethod]
    public async Task Evaluator_DeniesDifferentOwner()
    {
        var context = CapabilityContext.Create(
            tenantId: 11,
            tenantKey: "tenant-a",
            actorType: CapabilityActorType.User,
            actorId: "99",
            ownerId: 42,
            sessionId: null,
            workspaceId: null,
            moduleUid: "Senparc.Xncf.AgentsManager",
            pivotUid: null,
            capabilityKey: ChatTaskCapabilityPolicyEvaluator.StreamReadCapability,
            action: CapabilityAction.Read,
            channel: CapabilityChannel.Api,
            objectId: "7");

        var decision = await new ChatTaskCapabilityPolicyEvaluator().EvaluateAsync(context);

        Assert.IsFalse(decision.Allowed);
        Assert.AreEqual("agent.task.stream.denied.owner", decision.DecisionCode);
    }
}
