using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinMenuServiceTests
    {
        [TestMethod]
        public void NormalizeMenuJson_RemovesEmptyParentButtonFields()
        {
            var result = WeixinMenuService.NormalizeMenuJson(
                """
                {
                  "button": [
                    {
                      "name": "菜单",
                      "type": "",
                      "key": "",
                      "url": "",
                      "sub_button": [
                        {
                          "name": "打开",
                          "type": "view",
                          "url": "https://example.com",
                          "key": ""
                        }
                      ]
                    }
                  ]
                }
                """);

            var root = JObject.Parse(result);
            var parent = (JObject)root["button"][0];
            var child = (JObject)parent["sub_button"][0];

            Assert.IsNull(parent["type"]);
            Assert.IsNull(parent["key"]);
            Assert.IsNull(parent["url"]);
            Assert.AreEqual("view", child["type"].Value<string>());
            Assert.AreEqual("https://example.com", child["url"].Value<string>());
            Assert.IsNull(child["key"]);
        }

        [TestMethod]
        [ExpectedException(typeof(System.InvalidOperationException))]
        public void NormalizeMenuJson_RejectsLeafButtonWithoutType()
        {
            WeixinMenuService.NormalizeMenuJson(
                """{"button":[{"name":"菜单","type":"","key":""}]}""");
        }
    }
}
