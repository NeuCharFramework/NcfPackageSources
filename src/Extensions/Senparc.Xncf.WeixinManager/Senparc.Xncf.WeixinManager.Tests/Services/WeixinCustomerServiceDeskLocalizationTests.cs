using System.Globalization;
using System.Resources;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinCustomerServiceDeskLocalizationTests
    {
        [TestMethod]
        public void CustomerServiceDeskKeys_ResolveInChineseAndEnglish()
        {
            var resources = new ResourceManager(
                "Senparc.Xncf.WeixinManager.WeixinManagerResource",
                typeof(WeixinManagerResource).Assembly);

            var chineseStart = resources.GetString("CustomerService.StartConversation", CultureInfo.GetCultureInfo("zh-CN"));
            var englishStart = resources.GetString("CustomerService.StartConversation", CultureInfo.GetCultureInfo("en"));
            var chineseWindow = resources.GetString("CustomerService.WindowHint", CultureInfo.GetCultureInfo("zh-CN"));
            var englishWindow = resources.GetString("CustomerService.WindowHint", CultureInfo.GetCultureInfo("en"));
            var chineseSend = resources.GetString("CustomerService.SendMessage", CultureInfo.GetCultureInfo("zh-CN"));
            var englishSend = resources.GetString("CustomerService.SendMessage", CultureInfo.GetCultureInfo("en"));

            StringAssert.Contains(chineseStart, "会话");
            StringAssert.Contains(englishStart, "conversation");
            StringAssert.Contains(chineseWindow, "48");
            StringAssert.Contains(englishWindow, "48");
            StringAssert.Contains(chineseSend, "消息");
            StringAssert.Contains(englishSend, "message");
        }
    }
}
