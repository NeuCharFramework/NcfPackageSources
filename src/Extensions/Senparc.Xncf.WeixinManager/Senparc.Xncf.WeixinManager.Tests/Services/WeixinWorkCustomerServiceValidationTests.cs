using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;

namespace Senparc.Xncf.WeixinManager.Tests.Services;

[TestClass]
public class WeixinWorkCustomerServiceValidationTests
{
    [TestMethod]
    public void CustomerServiceIdsAreTrimmedAndWhitespaceIsRejected()
    {
        Assert.AreEqual(
            "wo@kfid",
            WeixinWorkCustomerServiceValidation.NormalizeId(
                "  wo@kfid  ",
                "客服账号 ID"));

        Assert.ThrowsException<ArgumentException>(() =>
            WeixinWorkCustomerServiceValidation.NormalizeId(
                "external user",
                "客户 UserId"));
    }

    [TestMethod]
    public void CustomerServiceStateAndSyncLimitsAreExplicitlyBounded()
    {
        WeixinWorkCustomerServiceValidation.ValidateServiceState(0);
        WeixinWorkCustomerServiceValidation.ValidateServiceState(1);
        WeixinWorkCustomerServiceValidation.ValidateServiceState(2);
        WeixinWorkCustomerServiceValidation.ValidateSyncLimit(1);
        WeixinWorkCustomerServiceValidation.ValidateSyncLimit(
            WeixinWorkCustomerServiceValidation.MaximumSyncPageSize);

        Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
            WeixinWorkCustomerServiceValidation.ValidateServiceState(3));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
            WeixinWorkCustomerServiceValidation.ValidateSyncLimit(0));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
            WeixinWorkCustomerServiceValidation.ValidatePage(
                0,
                WeixinWorkCustomerServiceValidation.MaximumPageSize + 1));
    }

    [TestMethod]
    public void SyncTokenAndTextHaveRequiredLengthChecks()
    {
        Assert.AreEqual(
            "sync-token",
            WeixinWorkCustomerServiceValidation.NormalizeSyncToken(" sync-token "));
        Assert.AreEqual(
            "hello",
            WeixinWorkCustomerServiceValidation.NormalizeText(" hello "));

        Assert.ThrowsException<ArgumentException>(() =>
            WeixinWorkCustomerServiceValidation.NormalizeSyncToken(" "));
        Assert.ThrowsException<ArgumentException>(() =>
            WeixinWorkCustomerServiceValidation.NormalizeText(" "));
        Assert.ThrowsException<ArgumentException>(() =>
            WeixinWorkCustomerServiceValidation.NormalizeText(
                new string('x', WeixinWorkCustomerServiceValidation.MaximumTextLength + 1)));
    }
}
