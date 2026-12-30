/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AgentTemplateProposalTests.cs
    File description: AgentTemplate proposal regression tests

    Modified by: Senparc - 20261218
    Change description: Verify protected parameter-field proposal handling.

----------------------------------------------------------------*/

using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Xncf.AgentsManager.Domain.Services;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models.Dto;

namespace Senparc.Xncf.AgentsManagerTests.Application;

[TestClass]
public class AgentTemplateProposalTests
{
    [TestMethod]
    public void ProposalCodec_RetainsSensitiveAgentFieldsForProtectedStorage()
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
        Assert.AreEqual("secret-hook-parameter", payload.HookRobotParameter);
        StringAssert.Contains(payload.McpEndpoints, "https://example.test");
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
