using System.Globalization;
using System.Resources;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinSimilarPickerLocalizationTests
    {
        [TestMethod]
        public void SimilarPickerKeys_ResolveInChineseAndEnglish()
        {
            var resources = new ResourceManager(
                "Senparc.Xncf.WeixinManager.WeixinManagerResource",
                typeof(WeixinManagerResource).Assembly);

            var chinesePayment = resources.GetString("Picker.SelectPayment", CultureInfo.GetCultureInfo("zh-CN"));
            var englishPayment = resources.GetString("Picker.SelectPayment", CultureInfo.GetCultureInfo("en"));
            var chineseMember = resources.GetString("Picker.SelectMember", CultureInfo.GetCultureInfo("zh-CN"));
            var englishMember = resources.GetString("Picker.SelectMember", CultureInfo.GetCultureInfo("en"));
            var chineseContact = resources.GetString("Picker.SelectContact", CultureInfo.GetCultureInfo("zh-CN"));
            var englishContact = resources.GetString("Picker.SelectContact", CultureInfo.GetCultureInfo("en"));

            StringAssert.Contains(chinesePayment, "订单");
            StringAssert.Contains(englishPayment, "payment");
            StringAssert.Contains(chineseMember, "成员");
            StringAssert.Contains(englishMember, "member");
            StringAssert.Contains(chineseContact, "联系人");
            StringAssert.Contains(englishContact, "contact");
        }
    }
}
