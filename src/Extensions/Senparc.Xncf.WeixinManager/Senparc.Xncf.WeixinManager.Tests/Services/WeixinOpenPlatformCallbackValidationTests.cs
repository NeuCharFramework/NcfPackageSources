using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;

namespace Senparc.Xncf.WeixinManager.Tests.Services;

[TestClass]
public class WeixinOpenPlatformCallbackValidationTests
{
    [TestMethod]
    public void VerifyTicketIsTrimmedBeforePersistence()
    {
        Assert.AreEqual(
            "ticket-value",
            WeixinOpenPlatformCallbackValidation.RequireVerifyTicket("  ticket-value  "));
    }

    [TestMethod]
    public void VerifyTicketRejectsBlankAndOversizedValues()
    {
        Assert.ThrowsException<InvalidOperationException>(() =>
            WeixinOpenPlatformCallbackValidation.RequireVerifyTicket(" "));
        Assert.ThrowsException<InvalidOperationException>(() =>
            WeixinOpenPlatformCallbackValidation.RequireVerifyTicket(new string('t', 4001)));
    }

    [TestMethod]
    public void AuthorizationCodeIsBoundedBeforeSdkUse()
    {
        Assert.AreEqual(
            "auth-code",
            WeixinOpenPlatformCallbackValidation.RequireAuthorizationCode(" auth-code "));
        Assert.ThrowsException<InvalidOperationException>(() =>
            WeixinOpenPlatformCallbackValidation.RequireAuthorizationCode(null));
        Assert.ThrowsException<InvalidOperationException>(() =>
            WeixinOpenPlatformCallbackValidation.RequireAuthorizationCode(new string('c', 513)));
    }

    [TestMethod]
    public void RefreshFailureCarriesCountsWithoutExposingTokens()
    {
        var exception = new WeixinOpenPlatformRefreshException(
            2,
            1,
            new[] { "authorizer-app: invalid refresh token" });

        Assert.AreEqual(2, exception.ListedCount);
        Assert.AreEqual(1, exception.RefreshedCount);
        StringAssert.Contains(exception.Message, "listed=2");
        Assert.IsFalse(exception.Message.Contains("refresh token", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public void QueryAuthArgumentsMatchInstalledSdkOrder()
    {
        var request = WeixinOpenPlatformService.BuildQueryAuthRequest(
            "component-app",
            "component-token",
            "authorization-code");

        Assert.AreEqual("component-app", request.ComponentAppId);
        Assert.AreEqual("component-token", request.ComponentAccessToken);
        Assert.AreEqual("authorization-code", request.AuthorizationCode);
    }
}
