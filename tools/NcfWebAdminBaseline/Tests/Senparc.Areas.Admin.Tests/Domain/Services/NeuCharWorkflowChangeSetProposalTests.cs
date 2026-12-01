using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Xncf.NeuCharWorkflow.Domain.Models.DatabaseModel;
using Senparc.Xncf.NeuCharWorkflow.Domain.Services;

namespace Senparc.Areas.Admin.Tests.Domain.Services;

[TestClass]
public class NeuCharWorkflowChangeSetProposalTests
{
    [TestMethod]
    public void ProposedVersion_RetainsChangeSetBindingWithoutLiveWorkflowMutation()
    {
        var changeSetId = Guid.NewGuid().ToString("D");
        var version = new NeuCharWorkflowVersion(
            workflowId: 7,
            revision: 4,
            name: "Workflow",
            description: "proposal",
            graphJson: "{\"nodes\":[],\"edges\":[]}",
            enabled: false,
            triggerType: "manual",
            triggerConfigJson: "{}",
            autoSaveMinutes: 3,
            adminUserId: 42,
            tenantId: 11,
            changeSetId);

        Assert.AreEqual(changeSetId, version.ChangeSetId);
        Assert.AreEqual("proposal", version.SaveSource);
        Assert.AreEqual(4, version.Revision);
        Assert.AreEqual(11, version.TenantId);
    }

    [TestMethod]
    public void WorkflowTargetHandler_ImplementsPromotionContract()
    {
        Assert.IsTrue(typeof(IChangeSetTargetPromoter)
            .IsAssignableFrom(typeof(NeuCharWorkflowChangeSetTargetHandler)));
        var handler = new NeuCharWorkflowChangeSetTargetHandler(null!, null!);
        Assert.AreEqual(ChangeSetTargetType.Workflow, handler.TargetType);
    }
}
