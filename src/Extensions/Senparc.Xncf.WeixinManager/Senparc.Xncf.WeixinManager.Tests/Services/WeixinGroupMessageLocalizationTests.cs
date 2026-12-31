using System.Globalization;
using System.Resources;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinGroupMessageLocalizationTests
    {
        [TestMethod]
        public void GroupMessagePickerKeys_ResolveInChineseAndEnglish()
        {
            var resources = new ResourceManager(
                "Senparc.Xncf.WeixinManager.WeixinManagerResource",
                typeof(WeixinManagerResource).Assembly);

            var chinesePicker = resources.GetString("Operations.SelectMedia", CultureInfo.GetCultureInfo("zh-CN"));
            var englishPicker = resources.GetString("Operations.SelectMedia", CultureInfo.GetCultureInfo("en"));
            var chineseHint = resources.GetString("Operations.MediaPickerHint", CultureInfo.GetCultureInfo("zh-CN"));
            var englishHint = resources.GetString("Operations.MediaPickerHint", CultureInfo.GetCultureInfo("en"));
            var chineseSubmitted = resources.GetString("Operations.GroupSubmitted", CultureInfo.GetCultureInfo("zh-CN"));
            var englishSubmitted = resources.GetString("Operations.GroupSubmitted", CultureInfo.GetCultureInfo("en"));

            StringAssert.Contains(chinesePicker, "素材");
            StringAssert.Contains(englishPicker, "media");
            StringAssert.Contains(chineseHint, "草稿");
            StringAssert.Contains(englishHint, "draft");
            StringAssert.Contains(chineseSubmitted, "提交");
            StringAssert.Contains(englishSubmitted, "submitted");
        }
    }
}
