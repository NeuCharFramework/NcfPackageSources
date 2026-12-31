using System.Globalization;
using System.Resources;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinBlacklistLocalizationTests
    {
        [TestMethod]
        public void BlacklistKeys_ResolveInChineseAndEnglish()
        {
            var resources = new ResourceManager(
                "Senparc.Xncf.WeixinManager.WeixinManagerResource",
                typeof(WeixinManagerResource).Assembly);

            var chineseTitle = resources.GetString("Blacklist.Title", CultureInfo.GetCultureInfo("zh-CN"));
            var englishTitle = resources.GetString("Blacklist.Title", CultureInfo.GetCultureInfo("en"));
            var chineseRemove = resources.GetString("Blacklist.Remove", CultureInfo.GetCultureInfo("zh-CN"));
            var englishRemove = resources.GetString("Blacklist.Remove", CultureInfo.GetCultureInfo("en"));
            var chineseSynced = resources.GetString("Blacklist.Synced", CultureInfo.GetCultureInfo("zh-CN"));
            var englishSynced = resources.GetString("Blacklist.Synced", CultureInfo.GetCultureInfo("en"));

            StringAssert.Contains(chineseTitle, "黑名单");
            StringAssert.Contains(englishTitle, "Blacklist");
            StringAssert.Contains(chineseRemove, "取消");
            StringAssert.Contains(englishRemove, "Unblock");
            StringAssert.Contains(chineseSynced, "{0}");
            StringAssert.Contains(englishSynced, "{3}");
            Assert.AreEqual(
                string.Format(CultureInfo.GetCultureInfo("zh-CN"), chineseSynced, 3, 1, 0, 2),
                "黑名单已同步：微信 3 人，新标记 1 人，取消标记 0 人，本地缺失 2 人。");

            var chineseMessages = resources.GetString("Kf.LoadMessages", CultureInfo.GetCultureInfo("zh-CN"));
            var englishMessages = resources.GetString("Kf.LoadMessages", CultureInfo.GetCultureInfo("en"));
            StringAssert.Contains(chineseMessages, "消息");
            StringAssert.Contains(englishMessages, "messages");
        }
    }
}
