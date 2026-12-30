using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services.OpenPlatform;
using System;

namespace Senparc.Xncf.WeixinManager.Tests.Services.OpenPlatform;

[TestClass]
public class WeixinOpenPlatformDiagnosticsValidationTests
{
    [TestMethod]
    public void PositiveIdsAreRequired()
    {
        Assert.AreEqual(
            7,
            WeixinOpenPlatformValidation.RequirePositiveId(7, "authorizerId"));
        Assert.ThrowsException<InvalidOperationException>(() =>
            WeixinOpenPlatformValidation.RequirePositiveId(0, "accountId"));
    }

    [TestMethod]
    public void MissingOrExpiringAccessTokensRequireRefresh()
    {
        var now = new DateTime(2026, 12, 27, 7, 0, 0, DateTimeKind.Utc);

        Assert.IsTrue(WeixinOpenPlatformValidation.ShouldRefreshAccessToken(
            null,
            null,
            now));
        Assert.IsTrue(WeixinOpenPlatformValidation.ShouldRefreshAccessToken(
            "token",
            now.AddSeconds(30),
            now));
        Assert.IsFalse(WeixinOpenPlatformValidation.ShouldRefreshAccessToken(
            "token",
            now.AddMinutes(2),
            now));
    }

    [TestMethod]
    public void AccessTokenWithoutExpiryCanBeUsedForReadOnlyDiagnostic()
    {
        Assert.IsFalse(WeixinOpenPlatformValidation.ShouldRefreshAccessToken(
            "protected-token-value-after-unprotect",
            null,
            new DateTime(2026, 12, 27, 7, 0, 0, DateTimeKind.Utc)));
    }
}
