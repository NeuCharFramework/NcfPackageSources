using System.Globalization;
using System.Resources;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinOfficialOpsLocalizationTests
    {
        [TestMethod]
        public void OfficialOpsKeys_ResolveInChineseAndEnglish()
        {
            var resources = new ResourceManager(
                "Senparc.Xncf.WeixinManager.WeixinManagerResource",
                typeof(WeixinManagerResource).Assembly);

            StringAssert.Contains(
                resources.GetString("Operations.AddTemplate", CultureInfo.GetCultureInfo("zh-CN")),
                "模板");
            StringAssert.Contains(
                resources.GetString("Operations.AddTemplate", CultureInfo.GetCultureInfo("en")),
                "template");
            StringAssert.Contains(
                resources.GetString("Kf.UploadHeadimg", CultureInfo.GetCultureInfo("zh-CN")),
                "头像");
            StringAssert.Contains(
                resources.GetString("Kf.UploadHeadimg", CultureInfo.GetCultureInfo("en")),
                "avatar");
            StringAssert.Contains(
                resources.GetString("Menu.Conditional", CultureInfo.GetCultureInfo("zh-CN")),
                "个性化");
            StringAssert.Contains(
                resources.GetString("Menu.Conditional", CultureInfo.GetCultureInfo("en")),
                "Personalized");
            StringAssert.Contains(
                resources.GetString("Account.CallbackIps", CultureInfo.GetCultureInfo("zh-CN")),
                "IP");
            StringAssert.Contains(
                resources.GetString("Account.CallbackIps", CultureInfo.GetCultureInfo("en")),
                "IP");
            StringAssert.Contains(
                resources.GetString("Operations.SubscribeTitle", CultureInfo.GetCultureInfo("zh-CN")),
                "订阅");
            StringAssert.Contains(
                resources.GetString("Operations.SubscribeTitle", CultureInfo.GetCultureInfo("en")),
                "Subscribe");
            StringAssert.Contains(
                resources.GetString("Media.UploadTemporary", CultureInfo.GetCultureInfo("zh-CN")),
                "临时");
            StringAssert.Contains(
                resources.GetString("Media.UploadTemporary", CultureInfo.GetCultureInfo("en")),
                "temporary");
            StringAssert.Contains(
                resources.GetString("Account.CallbackCheck", CultureInfo.GetCultureInfo("zh-CN")),
                "检测");
            StringAssert.Contains(
                resources.GetString("Account.CallbackCheck", CultureInfo.GetCultureInfo("en")),
                "check");
            StringAssert.Contains(
                resources.GetString("Account.Diagnostics", CultureInfo.GetCultureInfo("zh-CN")),
                "诊断");
            StringAssert.Contains(
                resources.GetString("Account.Diagnostics", CultureInfo.GetCultureInfo("en")),
                "diagnostic");
            StringAssert.Contains(
                resources.GetString("Account.CallbackCheckActionPing", CultureInfo.GetCultureInfo("zh-CN")),
                "Ping");
            StringAssert.Contains(
                resources.GetString("Account.CallbackPingResults", CultureInfo.GetCultureInfo("en")),
                "Ping");
            StringAssert.Contains(
                resources.GetString("Account.DiagnosticsTitle", CultureInfo.GetCultureInfo("zh-CN")),
                "{0}");
            StringAssert.Contains(
                resources.GetString("Account.DiagnosticsTitle", CultureInfo.GetCultureInfo("en")),
                "{0}");
        }
    }
}
