using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;

namespace Senparc.Xncf.WeixinManager.Tests.Services;

[TestClass]
public class WeixinMiniProgramReleaseTests
{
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
