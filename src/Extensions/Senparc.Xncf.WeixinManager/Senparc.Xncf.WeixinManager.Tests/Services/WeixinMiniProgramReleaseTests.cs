using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;

namespace Senparc.Xncf.WeixinManager.Tests.Services;

[TestClass]
public class WeixinMiniProgramReleaseTests
{
    [TestMethod]
    public void LargeAuditIdSurvivesBrowserRoundTripAsText()
    {
        var review = JObject.Parse("{\"auditid\":9007199254740993,\"status\":0}");
        WeixinMiniProgramReleaseService.NormalizeAuditId(review);
        Assert.AreEqual(JTokenType.String, review["auditid"].Type);
        Assert.AreEqual("9007199254740993", review.Value<string>("auditid"));
        WeixinMiniProgramReleaseService.RequireApproval(review, "9007199254740993");
    }

    [DataTestMethod]
    [DataRow("{\"auditid\":42,\"status\":false}", "42")]
    [DataRow("{\"auditid\":42,\"status\":0.1}", "42")]
    [DataRow("{\"auditid\":true,\"status\":0}", "True")]
    public void MalformedReviewDoesNotAuthorizeProductionRelease(string json, string id)
    {
        Assert.ThrowsException<InvalidOperationException>(() =>
            WeixinMiniProgramReleaseService.RequireApproval(JObject.Parse(json), id));
    }

    [TestMethod]
    public void ReleaseRequiresTheSameApprovedReview()
    {
        var review = new JObject { ["auditid"] = "42", ["status"] = 0 };
        WeixinMiniProgramReleaseService.RequireApproval(review, "42");
        Assert.ThrowsException<InvalidOperationException>(() => WeixinMiniProgramReleaseService.RequireApproval(review, "41"));
        review["status"] = 2;
        Assert.ThrowsException<InvalidOperationException>(() => WeixinMiniProgramReleaseService.RequireApproval(review, "42"));
        review.Remove("status");
        Assert.ThrowsException<InvalidOperationException>(() => WeixinMiniProgramReleaseService.RequireApproval(review, "42"));
    }
}
