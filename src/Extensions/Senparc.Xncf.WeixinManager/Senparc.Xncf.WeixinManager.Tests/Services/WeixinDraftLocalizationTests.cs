using System.Globalization;
using System.Resources;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinDraftLocalizationTests
    {
        [TestMethod]
        public void DraftEditorKeys_ResolveInChineseAndEnglish()
        {
            var resources = new ResourceManager(
                "Senparc.Xncf.WeixinManager.WeixinManagerResource",
                typeof(WeixinManagerResource).Assembly);

            var chineseLoading = resources.GetString("Mp.Draft.Loading", CultureInfo.GetCultureInfo("zh-CN"));
            var englishLoading = resources.GetString("Mp.Draft.Loading", CultureInfo.GetCultureInfo("en"));
            var chineseEditFailed = resources.GetString("Mp.Draft.EditFailed", CultureInfo.GetCultureInfo("zh-CN"));
            var englishEditFailed = resources.GetString("Mp.Draft.EditFailed", CultureInfo.GetCultureInfo("en"));

            StringAssert.Contains(chineseLoading, "草稿");
            StringAssert.Contains(englishLoading, "draft");
            StringAssert.Contains(chineseEditFailed, "编辑");
            StringAssert.Contains(englishEditFailed, "edit");
        }
    }
}
