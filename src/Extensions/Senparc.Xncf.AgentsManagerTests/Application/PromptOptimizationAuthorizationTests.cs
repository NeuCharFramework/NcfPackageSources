using System.Reflection;
using Senparc.Ncf.Core.Authorization;
using Senparc.Xncf.AreaBase.Admin.Filters;
using Senparc.Xncf.AgentsManager.OHS.Local.AppService;
using Senparc.Xncf.PromptRange.Abstractions.Events;

namespace Senparc.Xncf.AgentsManagerTests.Application;

[TestClass]
public class PromptOptimizationAuthorizationTests
{
    [TestMethod]
    public void LocalPromptOptimizationAppService_RequiresAdminOnlyPolicy()
    {
        var attribute = typeof(PromptOptimizationAppService)
            .GetCustomAttribute<ApiAuthorizeAttribute>();

        Assert.IsNotNull(attribute);
        Assert.AreEqual(NcfAuthorizationPolicyNames.AdminOnly, attribute.Policy);
    }

    [TestMethod]
    public void PromptOptimizationRequestEvent_PreservesInitiatingAdmin()
    {
        var request = new PromptOptimizationRequestEvent(
            "request-1",
            "range-1.1",
            "prompt",
            "improve",
            new OptimizationContext(7, 0.2f, 0.9f, 1000, 0, 0),
            42);

        Assert.AreEqual(42, request.AdminUserId);
    }
}
