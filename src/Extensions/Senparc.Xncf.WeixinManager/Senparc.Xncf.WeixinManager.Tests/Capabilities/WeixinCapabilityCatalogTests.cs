using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Capabilities;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Capabilities;

[TestClass]
public class WeixinCapabilityCatalogTests
{
    [TestMethod]
    public void PlatformHubDefinesFiveUniquePlatformContexts()
    {
        Assert.AreEqual(5, WeixinPlatformHubCatalog.All.Count);
        Assert.AreEqual(5, WeixinPlatformHubCatalog.All.Select(z => z.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.IsNotNull(WeixinPlatformHubCatalog.Find("MiniProgram"));
        Assert.IsNull(WeixinPlatformHubCatalog.Find("UnknownPlatform"));
    }

    [TestMethod]
    public void HubPreservesAccountScopeWithoutPassingDirectIdsToDelegatedApps()
    {
        string Link(string platform, string section) => WeixinPlatformHubCatalog.BuildSectionUrl(
            WeixinPlatformHubCatalog.Require(platform),
            WeixinPlatformHubCatalog.GetSections(platform).Single(x => x.Key == section), "a&b", 7);

        Assert.AreEqual("/Admin/WeixinManager/WeixinUser?uid=a%26b&mpId=7", Link("OfficialAccount", "audience"));
        Assert.AreEqual("/Admin/WeixinManager/MiniProgram/Releases?uid=a%26b", Link("MiniProgram", "versions"));
        Assert.AreEqual("/Admin/WeixinManager/WorkWeixin/Diagnostics?uid=a%26b&accountId=7", Link("WorkWeixin", "enterprise"));
        Assert.AreEqual("/Admin/WeixinManager/OpenPlatform/Diagnostics?uid=a%26b&accountId=7", Link("OpenPlatform", "component"));
        Assert.AreEqual("/Admin/WeixinManager/Payment/ApiV3?uid=a%26b&accountId=7", Link("Payment", "apiv3"));
    }

    [TestMethod]
    public void PlatformHubProvidesMultiLevelOperatorSectionsForEveryPlatform()
    {
        foreach (var platform in WeixinPlatformHubCatalog.All)
        {
            Assert.IsTrue(
                WeixinPlatformHubCatalog.GetSections(platform.Key).Count >= 3,
                platform.Key);
        }
    }

    [TestMethod]
    public void AreaMenuContainsOverviewAndAllFivePlatformBranches()
    {
        var platformMenu = new Senparc.Xncf.WeixinManager.Register()
            .AreaPageMenuTree
            .First(item => item.Id == "weixin-platform-hub");

        Assert.AreEqual(6, platformMenu.Children.Count);
        foreach (var platform in WeixinPlatformHubCatalog.All)
        {
            var branch = platformMenu.Children.FirstOrDefault(
                item => item.Id == "weixin-platform-" + platform.Key);
            Assert.IsNotNull(branch, platform.Key);
            Assert.IsTrue(branch.Children.Count >= 3, platform.Key);
        }
    }

    [TestMethod]
    public void CatalogCoversAllFivePlatforms()
    {
        foreach (var platform in Enum.GetValues<WeixinPlatformKind>())
        {
            Assert.IsTrue(WeixinCapabilityCatalog.All.Any(z => z.Platform == platform), platform.ToString());
        }
    }

    [TestMethod]
    public void EntriesAreUniquePerPlatform()
    {
        var duplicates = WeixinCapabilityCatalog.All
            .GroupBy(z => (z.Platform, z.ApiClass)).Where(g => g.Count() > 1).ToList();
        Assert.AreEqual(0, duplicates.Count);
    }

    [TestMethod]
    public void UnsupportedCapabilitiesAreReportedAsGapsNotDelivered()
    {
        var gaps = WeixinCapabilityCatalog.Query(null, null, WeixinImplementationStatus.SdkGap, null).ToList();
        Assert.IsTrue(gaps.All(z => z.MethodCount == 0 && !string.IsNullOrEmpty(z.Note)));
    }

    [TestMethod]
    public void QueryFiltersByPlatformAndKeyword()
    {
        var items = WeixinCapabilityCatalog.Query(WeixinPlatformKind.WorkWeixin, "meeting", null, null).ToList();
        Assert.IsTrue(items.Count > 0);
        Assert.IsTrue(items.All(z => z.Platform == WeixinPlatformKind.WorkWeixin));
    }
}

[TestClass]
public class WeixinTokenHealthServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void EvaluateClassifiesExpiryWindows()
    {
        Assert.AreEqual(WeixinTokenState.NotCached, WeixinTokenHealthService.Evaluate(null, Now));
        Assert.AreEqual(WeixinTokenState.Expired, WeixinTokenHealthService.Evaluate(Now.AddSeconds(-1), Now));
        Assert.AreEqual(WeixinTokenState.Expiring, WeixinTokenHealthService.Evaluate(Now.AddMinutes(5), Now));
        Assert.AreEqual(WeixinTokenState.Valid, WeixinTokenHealthService.Evaluate(Now.AddHours(1), Now));
    }

    [TestMethod]
    public void MaskNeverRevealsShortValues()
    {
        Assert.AreEqual("****", WeixinTokenHealthService.Mask("abcd"));
        Assert.AreEqual("wx1***678", WeixinTokenHealthService.Mask("wx1234567678"));
    }
}

[TestClass]
public class WeixinAccountOperationServiceTests
{
    [TestMethod]
    public void AuditMessageContainsOnlyOperatorActionAndAccountId()
    {
        var message = WeixinAccountOperationService.BuildAuditMessage("admin", "disable", 7);
        Assert.AreEqual("[WeixinManager.Audit] operator=admin action=disable account=7", message);
    }

    [TestMethod]
    public void AuditMessageFallsBackToUnknownOperator()
    {
        StringAssert.Contains(WeixinAccountOperationService.BuildAuditMessage(null, "enable", 1, "x"), "operator=unknown");
    }
}

[TestClass]
public class WeixinAuditLogTests
{
    [TestMethod]
    public void AuditEntitySanitizesSensitiveLengthFields()
    {
        var longAction = new string('x', 200);
        var log = Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.WeixinAuditLog.Create(
            1, Senparc.Weixin.PlatformType.MP, "admin", longAction, true,
            new string('d', 300), new string('e', 150));
        Assert.AreEqual(100, log.Action.Length);
        Assert.AreEqual(200, log.Detail.Length);
        Assert.AreEqual(100, log.ErrorCode.Length);
    }
}
