using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services;

[TestClass]
public class WeixinWorkDiagnosticsServiceTests
{
    [TestMethod]
    public void SdkErrorIncludesOperationAndCode()
    {
        var exception = new WeixinWorkDiagnosticsException(
            "成员 ID 列表", 40014, "invalid access token");

        StringAssert.Contains(exception.Message, "成员 ID 列表");
        StringAssert.Contains(exception.Message, "40014");
        Assert.AreEqual(40014, exception.ErrorCode);
    }

    [TestMethod]
    public void DiagnosticsResultContainsOnlyReadModels()
    {
        var result = new WeixinWorkDiagnostics(
            7,
            "企业微信",
            "corp-id",
            System.DateTimeOffset.UtcNow,
            new[] { new WeixinWorkDepartment(1, "总部", 0, 1) },
            new[] { new WeixinWorkMemberId("user-id", 1) },
            new[] { new WeixinWorkApplication("1000001", "通知", null) });

        Assert.AreEqual("corp-id", result.CorpId);
        Assert.AreEqual("user-id", result.MemberIds[0].UserId);
        Assert.AreEqual("1000001", result.Applications[0].AgentId);
    }
}
