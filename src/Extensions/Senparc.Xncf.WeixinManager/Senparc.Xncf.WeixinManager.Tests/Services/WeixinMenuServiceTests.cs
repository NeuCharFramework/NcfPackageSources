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
        public void NormalizeMenuJson_AllowsAsciiNamesWithinOfficialByteLimits()
        {
            var result = WeixinMenuService.NormalizeMenuJson(
                """{"button":[{"name":"Senparc.Weixin","type":"view","url":"https://example.com"}]}""");

            Assert.AreEqual("Senparc.Weixin", JObject.Parse(result)["button"][0]["name"].Value<string>());
        }

        [TestMethod]
        public void NormalizeMenuJson_RemovesOptionalNullFieldsFromViewButtons()
        {
            var result = WeixinMenuService.NormalizeMenuJson(
                """
                {
                  "button": [
                    {
                      "type": "view",
                      "key": null,
                      "name": "SDK 官网",
                      "url": "https://weixin.senparc.com",
                      "appid": null,
                      "pagepath": null,
                      "media_id": null,
                      "article_id": null,
                      "sub_button": []
                    }
                  ]
                }
                """);

            var button = (JObject)JObject.Parse(result)["button"][0];
            Assert.AreEqual("view", button["type"].Value<string>());
            Assert.AreEqual("https://weixin.senparc.com", button["url"].Value<string>());
            Assert.IsNull(button["key"]);
            Assert.IsNull(button["appid"]);
            Assert.IsNull(button["sub_button"]);
        }

        [TestMethod]
        public void NormalizeMenuJson_AllowsFourHanCharactersAndEightHanSubmenuCharacters()
        {
            var result = WeixinMenuService.NormalizeMenuJson(
                """{"button":[{"name":"一级菜单","sub_button":[{"name":"二级菜单名称","type":"view","url":"https://example.com"}]}]}""");

            Assert.AreEqual("一级菜单", JObject.Parse(result)["button"][0]["name"].Value<string>());
        }

        [TestMethod]
        [ExpectedException(typeof(System.InvalidOperationException))]
        public void NormalizeMenuJson_RejectsLeafButtonWithoutType()
        {
            WeixinMenuService.NormalizeMenuJson(
                """{"button":[{"name":"菜单","type":"","key":""}]}""");
        }

        [TestMethod]
        [ExpectedException(typeof(System.InvalidOperationException))]
        public void NormalizeMenuJson_RejectsRootNameOverSixteenUtf8Bytes()
        {
            WeixinMenuService.NormalizeMenuJson(
                """{"button":[{"name":"12345678901234567","type":"view","url":"https://example.com"}]}""");
        }

        [TestMethod]
        [ExpectedException(typeof(System.InvalidOperationException))]
        public void NormalizeMenuJson_RejectsMoreThanFourHanCharactersInRootName()
        {
            WeixinMenuService.NormalizeMenuJson(
                """{"button":[{"name":"一二三四五","type":"view","url":"https://example.com"}]}""");
        }
    }
}
