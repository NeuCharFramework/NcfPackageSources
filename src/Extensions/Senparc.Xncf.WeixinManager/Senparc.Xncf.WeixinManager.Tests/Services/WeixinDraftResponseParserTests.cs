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

        [TestMethod]
        public void ParseDraftDetail_ReadsNewsItemsAndNumericCoverFlag()
        {
            const string response = """
                {
                  "news_item": [
                    {
                      "title": "头条",
                      "author": "作者甲",
                      "digest": "摘要甲",
                      "content": "<p>正文甲</p>",
                      "content_source_url": "https://example.com/a",
                      "thumb_media_id": "cover-1",
                      "show_cover_pic": 1
                    },
                    {
                      "title": "次条",
                      "author": "作者乙",
                      "digest": "摘要乙",
                      "content": "<p>正文乙</p>",
                      "content_source_url": "https://example.com/b",
                      "thumb_media_id": "cover-2",
                      "show_cover_pic": "0"
                    }
                  ]
                }
                """;

            var articles = WeixinOfficialAccountGateway.ParseDraftDetail(response);

            Assert.AreEqual(2, articles.Count);
            Assert.AreEqual("头条", articles[0].Title);
            Assert.AreEqual("作者甲", articles[0].Author);
            Assert.AreEqual("<p>正文甲</p>", articles[0].Content);
            Assert.AreEqual("cover-1", articles[0].ThumbMediaId);
            Assert.AreEqual("1", articles[0].ShowCoverPic);
            Assert.AreEqual("次条", articles[1].Title);
            Assert.AreEqual("0", articles[1].ShowCoverPic);
        }

        [TestMethod]
        public void ParseDraftDetail_ThrowsWhenWeixinReturnsError()
        {
            const string response = """{"errcode":40007,"errmsg":"invalid media_id"}""";

            var exception = Assert.ThrowsException<System.InvalidOperationException>(
                () => WeixinOfficialAccountGateway.ParseDraftDetail(response));

            StringAssert.Contains(exception.Message, "40007");
            StringAssert.Contains(exception.Message, "invalid media_id");
        }

        [TestMethod]
        public void ParseDraftDetail_ReturnsEmptyWhenNewsItemIsMissing()
        {
            var articles = WeixinOfficialAccountGateway.ParseDraftDetail("{}");

            Assert.AreEqual(0, articles.Count);
        }
    }
}
