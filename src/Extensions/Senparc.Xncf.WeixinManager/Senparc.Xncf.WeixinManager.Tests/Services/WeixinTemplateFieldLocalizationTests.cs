using System.Globalization;
using System.Resources;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinTemplateFieldLocalizationTests
    {
        [TestMethod]
        public void TemplateFieldKeys_ResolveInChineseAndEnglish()
        {
            var resources = new ResourceManager(
                "Senparc.Xncf.WeixinManager.WeixinManagerResource",
                typeof(WeixinManagerResource).Assembly);

            var chineseRequired = resources.GetString("Operations.TemplateFieldRequired", CultureInfo.GetCultureInfo("zh-CN"));
            var englishRequired = resources.GetString("Operations.TemplateFieldRequired", CultureInfo.GetCultureInfo("en"));
            var chineseHint = resources.GetString("Operations.TemplateFieldsHint", CultureInfo.GetCultureInfo("zh-CN"));
            var englishHint = resources.GetString("Operations.TemplateFieldsHint", CultureInfo.GetCultureInfo("en"));

            StringAssert.Contains(chineseRequired, "字段");
            StringAssert.Contains(englishRequired, "field");
            StringAssert.Contains(chineseHint, "模板");
            StringAssert.Contains(englishHint, "template");
        }
    }
}
