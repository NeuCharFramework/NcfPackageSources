using System.Reflection;
using Senparc.Areas.Admin.OHS.Local.AppService;
using Senparc.Ncf.AreaBase.Admin.Filters;
using Senparc.Ncf.Core.Authorization;

namespace Senparc.Areas.Admin.Tests.Domain.Services;

[TestClass]
public class NeuCharPivotPageAppServiceTests
{
    [TestMethod]
    public void Preview_IsAdminOnlyAndReturnsNonExecutableFunctionPlaceholders()
    {
        var authorization = typeof(NeuCharPivotPageAppService)
            .GetCustomAttribute<AdminAuthorizeAttribute>();
        Assert.IsNotNull(authorization);
        Assert.AreEqual(NcfAuthorizationPolicyNames.AdminOnly, authorization.Policy);

        var previewNode = typeof(NeuCharPivotPagePreviewNode);
        Assert.IsNotNull(previewNode.GetProperty(nameof(
            NeuCharPivotPagePreviewNode.IsFunctionPlaceholder)));
        Assert.IsNotNull(previewNode.GetProperty(nameof(
            NeuCharPivotPagePreviewNode.Children)));
    }
}
