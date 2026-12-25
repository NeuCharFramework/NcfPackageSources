using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Senparc.Ncf.Core.Areas;
using Senparc.Ncf.XncfBase;
using System.Reflection;
using Senparc.Areas.Admin.OHS.Local.AppService;
using Senparc.Areas.Admin.Domain.Services;
using Senparc.Ncf.Shared.Abstractions.Pivot;
using Senparc.Ncf.AreaBase.Admin.Filters;
using Senparc.Ncf.Core.Authorization;
using Senparc.Xncf.AreaBase.Admin.Filters;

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
        Assert.IsNotNull(typeof(NeuCharPivotPageService).GetMethod(nameof(
            NeuCharPivotPageService.GetPublishedAsync)));
    }

    [TestMethod]
    public void PublishedStaticValidation_RejectsFunctionNodesWithoutTransferringOwnerAccess()
    {
        var definition = PivotPageDefinition.Create(
            "orders",
            "Orders",
            tenantId: 11,
            ownerId: 42,
            parameters: Array.Empty<string>(),
            nodes: new[]
            {
                PivotPageNode.FunctionNode(
                    "orders",
                    "module",
                    "orders.list",
                    PivotPageScope.Tenant)
            });

        var result = PivotPageDefinitionValidator.ValidatePublishedStatic(definition, 11);

        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(error => error.Code.Contains("function", StringComparison.OrdinalIgnoreCase)));
        Assert.IsTrue(PivotPageDefinitionValidator.ValidatePublishedStatic(definition, 12)
            .Errors.Any(error => error.Code == "page.tenant.mismatch"));
    }

    [TestMethod]
    public void PublishedPageRuntime_UsesAuthenticatedApiWithoutAdminOnlyPolicy()
    {
        var authorization = typeof(NeuCharPivotPublishedPageAppService)
            .GetCustomAttribute<ApiAuthorizeAttribute>();
        Assert.IsNotNull(authorization);
        Assert.IsTrue(string.IsNullOrWhiteSpace(authorization!.Policy));
        Assert.IsNotNull(typeof(NeuCharPivotPublishedPageAppService).GetMethod(
            nameof(NeuCharPivotPublishedPageAppService.GetPublishedAsync)));
        Assert.IsNotNull(typeof(NeuCharPivotPublishedPageAppService).GetMethod(
            nameof(NeuCharPivotPublishedPageAppService.CanExecutePublishedFunctionAsync)));
        Assert.IsNotNull(typeof(NeuCharPivotPublishedPageAppService).GetMethod(
            nameof(NeuCharPivotPublishedPageAppService.ExecutePublishedFunctionAsync)));
    }

    [TestMethod]
    public void VirtualPageMenu_AppendsToRegisteredAreaParent()
    {
        var register = new TestRegister();
        var service = new NeuCharPivotVirtualPageService(null, null);

        var menu = service.BuildAreaMenu(register);

        Assert.AreEqual(1, menu.Count);
        Assert.AreEqual("settings", menu[0].Id);
        Assert.AreEqual(1, menu[0].Children.Count);
        Assert.AreEqual("Virtual", menu[0].Children[0].Name);
        StringAssert.Contains(
            menu[0].Children[0].Url,
            "moduleUid=module.test");
        StringAssert.Contains(
            menu[0].Children[0].Url,
            "pageKey=module.test%3Aoverview");
    }

    [TestMethod]
    public void VirtualPageMenu_IsAvailableToNonAreaXncfModules()
    {
        var register = new NonAreaTestRegister();
        var service = new NeuCharPivotVirtualPageService(null, null);

        var menu = service.BuildModuleMenu(register);

        Assert.AreEqual(1, menu.Count);
        Assert.AreEqual("Virtual", menu[0].Name);
        StringAssert.Contains(menu[0].Url, "moduleUid=module.non-area");
    }

    private sealed class TestRegister : XncfRegisterBase, IAreaRegister
    {
        public override string Name => "Test";
        public override string Uid => "module.test";
        public override string Version => "1.0.0";
        public override string MenuName => "Test";
        public override string Icon => "fa fa-test";
        public override string Description => "Test";
        public string HomeUrl => "/Admin/Test";
        public List<AreaPageMenuItem> AreaPageMenuItems =>
            new()
            {
                new AreaPageMenuItem(
                    "settings",
                    "/Admin/Test/Settings",
                    "Settings",
                    "fa fa-cog",
                    null,
                    Senparc.Ncf.Core.Models.DataBaseModel.MenuType.菜单)
            };

        public IReadOnlyList<PivotPageRegistration> PivotPageRegistrations =>
            new[]
            {
                new PivotPageRegistration(
                    "overview",
                    "Virtual",
                    parentMenuId: "settings")
            };

        public IMvcBuilder AuthorizeConfig(IMvcBuilder builder, IHostEnvironment env) => builder;
    }

    private sealed class NonAreaTestRegister : XncfRegisterBase
    {
        public override string Name => "Non-area test";
        public override string Uid => "module.non-area";
        public override string Version => "1.0.0";
        public override string MenuName => "Non-area test";
        public override string Icon => "fa fa-test";
        public override string Description => "Test";

        public override IReadOnlyList<PivotPageRegistration> PivotPageRegistrations =>
            new[]
            {
                new PivotPageRegistration("overview", "Virtual")
            };
    }
}
