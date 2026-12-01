using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Xncf.AgentsManager.Domain.Services;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models;

namespace Senparc.Xncf.AgentsManagerTests.Application;

[TestClass]
public class AgentTemplateProposalTests
{
    [TestMethod]
    public void ProposalCodec_ExcludesSensitiveLiveFields()
    {
        var template = new AgentTemplate(
            "agent",
            "prompt",
            true,
            "description",
            "prompt-code",
            HookRobotType.None,
            "secret-hook-parameter",
            functionCallNames: "function");
        template.AddMcpEndpoint("endpoint", "https://example.test");

        var payload = AgentTemplateProposalCodec.FromEntity(template);
        var json = System.Text.Json.JsonSerializer.Serialize(payload);

        Assert.IsFalse(json.Contains("secret-hook-parameter", StringComparison.Ordinal));
        Assert.IsFalse(json.Contains("https://example.test", StringComparison.Ordinal));
        Assert.IsTrue(json.Contains("prompt-code", StringComparison.Ordinal));
    }

    [TestMethod]
    public void AgentTargetHandler_ImplementsPromotionAndRollbackContracts()
    {
        Assert.IsTrue(typeof(IChangeSetTargetHandler)
            .IsAssignableFrom(typeof(AgentTemplateChangeSetTargetHandler)));
        Assert.IsTrue(typeof(IChangeSetTargetPromoter)
            .IsAssignableFrom(typeof(AgentTemplateChangeSetTargetHandler)));
        var handler = new AgentTemplateChangeSetTargetHandler(null!, null!);
        Assert.AreEqual(ChangeSetTargetType.Agent, handler.TargetType);
    }
}
