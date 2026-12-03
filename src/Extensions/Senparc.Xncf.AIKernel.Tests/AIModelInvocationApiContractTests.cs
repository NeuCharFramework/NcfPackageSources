using System.Reflection;
using Senparc.Ncf.Core.Authorization;
using Senparc.Xncf.AIKernel.OHS.Local.AppService;
using Senparc.Xncf.AIKernel.OHS.Local.PL;
using Senparc.Xncf.AreaBase.Admin.Filters;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class AIModelInvocationApiContractTests
{
    [TestMethod]
    public void RoutedInvocationIsProtectedAndReturnsRouteMetadata()
    {
        var serviceType = typeof(AITokenMonitorAppService);
        var authorization = serviceType.GetCustomAttribute<ApiAuthorizeAttribute>();
        var method = serviceType.GetMethod(nameof(
            AITokenMonitorAppService.RunRoutedModelWithMonitorAsync));

        Assert.IsNotNull(authorization);
        Assert.IsNotNull(method);
        Assert.AreEqual(1, method.GetParameters().Length);
        Assert.AreEqual(
            typeof(AITokenMonitor_RunRoutedModelRequest),
            method.GetParameters()[0].ParameterType);

        Assert.IsNotNull(typeof(AITokenMonitor_RunModelResponse)
            .GetProperty(nameof(AITokenMonitor_RunModelResponse.SelectedModelId)));
        Assert.IsNotNull(typeof(AITokenMonitor_RunModelResponse)
            .GetProperty(nameof(AITokenMonitor_RunModelResponse.SelectedModelAlias)));
        Assert.IsNotNull(typeof(AITokenMonitor_RunModelResponse)
            .GetProperty(nameof(AITokenMonitor_RunModelResponse.RouteReason)));
    }
}
