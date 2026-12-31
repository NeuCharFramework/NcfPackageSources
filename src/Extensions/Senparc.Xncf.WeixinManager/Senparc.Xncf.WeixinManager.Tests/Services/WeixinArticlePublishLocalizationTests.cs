using System.Globalization;
using System.Resources;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinArticlePublishLocalizationTests
    {
        [TestMethod]
        public void PublishHint_ResolvesInChineseAndEnglish()
        {
            var resources = new ResourceManager(
                "Senparc.Xncf.WeixinManager.WeixinManagerResource",
                typeof(WeixinManagerResource).Assembly);

            var chinese = resources.GetString("Article.PublishHint", CultureInfo.GetCultureInfo("zh-CN"));
            var english = resources.GetString("Article.PublishHint", CultureInfo.GetCultureInfo("en"));
            var help = resources.GetString("Article.PublishHelp", CultureInfo.GetCultureInfo("zh-CN"));

            StringAssert.Contains(chinese, "发布接口");
            StringAssert.Contains(chinese, "不会立刻群发给粉丝");
            StringAssert.Contains(english, "publish API");
            StringAssert.Contains(english, "does not mass-send to followers");
            Assert.AreEqual("发布说明", help);
        }
    }
}
