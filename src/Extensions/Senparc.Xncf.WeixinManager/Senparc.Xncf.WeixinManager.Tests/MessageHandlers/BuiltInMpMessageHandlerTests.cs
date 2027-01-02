using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Weixin.MP.Entities;
using Senparc.Weixin.MP.Entities.Request;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.MessageHandler;

namespace Senparc.Xncf.WeixinManager.Tests.MessageHandlers
{
    [TestClass]
    public class BuiltInMpMessageHandlerTests
    {
        [TestMethod]
        public void CreatePayload_PreservesTextMessageContentAndSender()
        {
            var request = new RequestMessageText
            {
                FromUserName = "openid-test",
                Content = "hello"
            };

            using var payload = JsonDocument.Parse(BuiltInMpMessageHandler.CreatePayload(request));

            Assert.AreEqual("openid-test", payload.RootElement.GetProperty("FromUserName").GetString());
            Assert.AreEqual("hello", payload.RootElement.GetProperty("Content").GetString());
        }

        [TestMethod]
        public void PublishCompletion_UpdatesPublishRecordAndArticleState()
        {
            var article = new WeixinArticle(1, "title");
            article.SetCurrentVersion(1);
            article.MarkDraftSynced("media-1");
            article.MarkPublishSubmitted("publish-1");
            var publishRecord = new WeixinArticlePublishRecord(1, article.Id, 1, "publish", "admin");
            publishRecord.MarkSubmitted("publish-1");

            publishRecord.MarkCompleted(false, "failure", "remote publish failed");
            article.MarkPublishCompleted(false);

            Assert.AreEqual("failed", publishRecord.Status);
            Assert.AreEqual("failure", publishRecord.ErrorCode);
            Assert.AreEqual("remote-draft", article.Status);

            publishRecord.MarkCompleted(true);
            article.MarkPublishCompleted(true);

            Assert.AreEqual("succeeded", publishRecord.Status);
            Assert.IsNotNull(publishRecord.CompletedAt);
            Assert.AreEqual("published", article.Status);
            Assert.IsNotNull(article.LastPublishedAt);
        }
    }
}
