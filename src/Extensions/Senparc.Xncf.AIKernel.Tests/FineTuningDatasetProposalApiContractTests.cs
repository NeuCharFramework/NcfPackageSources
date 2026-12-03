using System.Reflection;
using Senparc.Xncf.AIKernel.Domain.Models.FineTuning;
using Senparc.Xncf.AIKernel.Models.DatabaseModel.Dto;
using Senparc.Xncf.AIKernel.OHS.Local.AppService;
using Senparc.Xncf.AIKernel.OHS.Local.PL;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningDatasetProposalApiContractTests
{
    [TestMethod]
    public void ProposalEndpointsExposeCreateListApproveAndRejectBoundaries()
    {
        var type = typeof(AIFineTuningAppService);
        var create = type.GetMethod(nameof(AIFineTuningAppService.CreateDatasetProposalAsync));
        var list = type.GetMethod(nameof(AIFineTuningAppService.GetDatasetProposalsAsync));
        var approve = type.GetMethod(nameof(AIFineTuningAppService.ApproveDatasetProposalAsync));
        var reject = type.GetMethod(nameof(AIFineTuningAppService.RejectDatasetProposalAsync));
        var behavior = type.GetMethod(nameof(AIFineTuningAppService.CreateBehaviorDatasetProposalAsync));
        var start = type.GetMethod(nameof(AIFineTuningAppService.StartApprovedDatasetProposalJobAsync));

        Assert.IsNotNull(create);
        Assert.IsNotNull(list);
        Assert.IsNotNull(type.GetMethod(nameof(AIFineTuningAppService.GetPendingDatasetProposalsAsync)));
        Assert.IsNotNull(approve);
        Assert.IsNotNull(reject);
        Assert.IsNotNull(behavior);
        Assert.IsNotNull(start);
        Assert.AreEqual(typeof(FineTuningDatasetProposal_CreateRequest),
            create!.GetParameters()[0].ParameterType);
        Assert.AreEqual(typeof(int), approve!.GetParameters()[0].ParameterType);
        Assert.AreEqual(typeof(int), reject!.GetParameters()[0].ParameterType);
        Assert.AreEqual(typeof(FineTuningBehaviorDatasetProposal_CreateRequest),
            behavior!.GetParameters()[0].ParameterType);
        Assert.AreEqual(typeof(FineTuningJobRequest), start!.GetParameters()[2].ParameterType);
        Assert.IsNotNull(type.GetMethod(nameof(AIFineTuningAppService.GetFineTuningModelProposalsAsync)));
        var createModel = type.GetMethod(nameof(
            AIFineTuningAppService.CreateFineTuningModelProposalAsync));
        Assert.IsNotNull(createModel);
        Assert.AreEqual(typeof(FineTuningModelProposal_CreateRequest),
            createModel!.GetParameters()[0].ParameterType);
        Assert.IsNotNull(type.GetMethod(nameof(AIFineTuningAppService.GetPendingFineTuningModelProposalsAsync)));
        Assert.IsNotNull(type.GetMethod(nameof(AIFineTuningAppService.ApproveFineTuningModelProposalAsync)));
        Assert.IsNotNull(type.GetMethod(nameof(AIFineTuningAppService.CreateFineTuningModelDraftAsync)));
        Assert.IsNotNull(type.GetMethod(nameof(AIFineTuningAppService.RollbackFineTuningModelAsync)));
        Assert.IsNotNull(type.GetMethod(nameof(AIFineTuningAppService.PublishFineTuningModelProposalAsync)));
        Assert.IsNotNull(type.GetMethod(nameof(
            AIFineTuningAppService.ReconcileFineTuningRuntimeDeploymentsAsync)));
    }

    [TestMethod]
    public void ProposalResponseDoesNotExposeRawJsonlContent()
    {
        var properties = typeof(AIFineTuningDatasetProposalDto)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name)
            .ToArray();

        Assert.IsFalse(properties.Any(name =>
            name.Equals("TrainingJsonl", StringComparison.Ordinal)
            || name.Equals("EvaluationJsonl", StringComparison.Ordinal)
            || name.Contains("RawContent", StringComparison.OrdinalIgnoreCase)));
    }
}
