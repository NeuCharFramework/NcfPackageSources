using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinDraftResponseParserTests
    {
        [TestMethod]
        public void ParseDraftListItems_AcceptsNumericShowCoverPicFromFakeWeixinResponse()
        {
            const string response = """
                {
                  "total_count": 1,
                  "item": [
                    {
                      "media_id": "draft-media-1",
                      "content": {
                        "news_item": [
                          {
                            "title": "Fake article",
                            "show_cover_pic": 1
                          }
                        ]
                      },
                      "update_time": 1766580000
                    }
                  ]
                }
                """;

            var items = WeixinOfficialAccountGateway.ParseDraftListItems(response);
            var article = items[0].GetProperty("content").GetProperty("news_item")[0];

            Assert.AreEqual(1, items.Count);
            Assert.AreEqual("draft-media-1", items[0].GetProperty("media_id").GetString());
            Assert.AreEqual(1, article.GetProperty("show_cover_pic").GetInt32());
        }

        [TestMethod]
        public void ParseDraftListItems_AcceptsStringErrorCodeFromFakeWeixinResponse()
        {
            const string response = """{"errcode":"48001","errmsg":"api unauthorized"}""";

            var exception = Assert.ThrowsException<System.InvalidOperationException>(
                () => WeixinOfficialAccountGateway.ParseDraftListItems(response));

            StringAssert.Contains(exception.Message, "48001");
            StringAssert.Contains(exception.Message, "api unauthorized");
        }

        [TestMethod]
        public void ParseDraftListItems_ReturnsEmptyForMissingFakeItems()
        {
            var items = WeixinOfficialAccountGateway.ParseDraftListItems("{}");

            Assert.AreEqual(0, items.Count);
        }
    }
}
