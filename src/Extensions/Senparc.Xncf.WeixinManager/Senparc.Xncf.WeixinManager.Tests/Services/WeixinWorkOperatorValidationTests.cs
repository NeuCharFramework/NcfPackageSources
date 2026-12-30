using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;

namespace Senparc.Xncf.WeixinManager.Tests.Services;

[TestClass]
public class WeixinWorkOperatorValidationTests
{
    [TestMethod]
    public void NormalizeUserIdTrimsAnOperatorValue()
    {
        var value = WeixinWorkOperatorValidation.NormalizeUserId(
            "  member-001  ", "成员 UserId");

        Assert.AreEqual("member-001", value);
    }

    [TestMethod]
    public void NormalizeUserIdRejectsWhitespaceInsideAnIdentifier()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            WeixinWorkOperatorValidation.NormalizeUserId(
                "member 001", "成员 UserId"));
    }

    [TestMethod]
    public void DepartmentAndContactLimitsAreExplicitlyBounded()
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
            WeixinWorkOperatorValidation.ValidateDepartmentId(0));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
            WeixinWorkOperatorValidation.ValidateContactLimit(
                WeixinWorkOperatorValidation.MaximumContactInventorySize + 1));

        WeixinWorkOperatorValidation.ValidateDepartmentId(1);
        WeixinWorkOperatorValidation.ValidateContactLimit(
            WeixinWorkOperatorValidation.MaximumContactInventorySize);
    }

    [TestMethod]
    public void ContactInventoryResultCarriesTruncationState()
    {
        var result = new WeixinWorkContactInventory(
            7,
            "企业微信",
            "member-001",
            DateTimeOffset.UtcNow,
            Array.Empty<WeixinWorkExternalContact>(),
            true);

        Assert.IsTrue(result.Truncated);
        Assert.AreEqual("member-001", result.OwnerUserId);
    }
}
