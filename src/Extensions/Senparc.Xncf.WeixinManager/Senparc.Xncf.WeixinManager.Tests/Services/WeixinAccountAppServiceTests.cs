using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.Authorization;
using Senparc.Xncf.AreaBase.Admin.Filters;
using Senparc.Xncf.WeixinManager.OHS.Local.AppService;

namespace Senparc.Xncf.WeixinManager.Tests.Services;

[TestClass]
public class WeixinAccountAppServiceTests
{
    [TestMethod]
    public void GetWeixinAccounts_IsAdminOnlyAndFunctionRendered()
    {
        var serviceType = typeof(WeixinAccountAppService);
        var authorization = serviceType.GetCustomAttribute<ApiAuthorizeAttribute>();
        var method = serviceType.GetMethod(nameof(WeixinAccountAppService.GetWeixinAccounts));
        var function = method?.GetCustomAttribute<FunctionRenderAttribute>();

        Assert.IsNotNull(authorization);
        Assert.AreEqual(NcfAuthorizationPolicyNames.AdminOnly, authorization.Policy);
        Assert.IsNotNull(method);
        Assert.IsNotNull(function);
        Assert.AreEqual("AdminChat.Function.GetWeixinAccounts", function.NameResourceKey);
        Assert.AreEqual(
            "AdminChat.Function.GetWeixinAccountsDescription",
            function.DescriptionResourceKey);
    }
}
