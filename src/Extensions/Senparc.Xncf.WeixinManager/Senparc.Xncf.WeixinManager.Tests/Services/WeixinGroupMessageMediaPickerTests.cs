using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinGroupMessageMediaPickerTests
    {
        [TestMethod]
        public void FromDraft_UsesDraftMediaIdAsMpNews()
        {
            using var document = JsonDocument.Parse("""
                {
                  "media_id": "draft-media-1",
                  "content": { "news_item": [ { "title": "今日推文" } ] }
                }
                """);

            var option = WeixinGroupMessageMediaPicker.FromDraft(document.RootElement);

            Assert.IsNotNull(option);
            Assert.AreEqual("draft-media-1", option.MediaId);
            Assert.AreEqual("今日推文", option.Name);
            Assert.AreEqual("draft", option.Source);
            Assert.AreEqual("mpnews", option.MessageType);
        }

        [TestMethod]
        public void FromAsset_MapsLibraryTypesAndSkipsArticleImagesWithoutRemoteId()
        {
            var image = new WeixinMediaAsset(1, "image", "封面图", "cover.png", "image/png", 12,
                "image-media-1", "https://example.test/cover.png", false);
            var news = new WeixinMediaAsset(1, "news", "图文素材", null, null, 0,
                "news-media-1", null, false);
            var localOnly = new WeixinMediaAsset(1, "article-image", "正文图", "inline.png", "image/png", 8,
                null, null, true);

            var imageOption = WeixinGroupMessageMediaPicker.FromAsset(image);
            var newsOption = WeixinGroupMessageMediaPicker.FromAsset(news);

            Assert.AreEqual("image", imageOption.MessageType);
            Assert.AreEqual("image-media-1", imageOption.MediaId);
            Assert.AreEqual("mpnews", newsOption.MessageType);
            Assert.IsNull(WeixinGroupMessageMediaPicker.FromAsset(localOnly));
            Assert.IsFalse(WeixinGroupMessageMediaPicker.IsMassSendAssetType("article-cover"));
            Assert.IsTrue(WeixinGroupMessageMediaPicker.IsMassSendAssetType("voice"));
        }

        [TestMethod]
        public void FromArticle_IncludesDraftMediaIdAndSkipsPublishingArticles()
        {
            var draft = new WeixinArticle(1, "草稿标题");
            draft.MarkDraftSynced("article-draft-1");
            var publishing = new WeixinArticle(1, "发布中");
            publishing.MarkDraftSynced("article-publishing-1");
            publishing.MarkPublishSubmitted("publish-1");

            var option = WeixinGroupMessageMediaPicker.FromArticle(draft);

            Assert.AreEqual("article-draft-1", option.MediaId);
            Assert.AreEqual("草稿标题", option.Name);
            Assert.AreEqual("article", option.Source);
            Assert.AreEqual("mpnews", option.MessageType);
            Assert.IsNull(WeixinGroupMessageMediaPicker.FromArticle(publishing));
        }

        [TestMethod]
        public void Merge_PrefersDraftOverDuplicateMediaId()
        {
            var draft = new WeixinGroupMessageMediaOption("same-id", "草稿", "draft", "mpnews", null);
            var article = new WeixinGroupMessageMediaOption("same-id", "本地文章", "article", "mpnews", null);
            var image = new WeixinGroupMessageMediaOption("image-id", "图片", "image", "image", null);

            var merged = WeixinGroupMessageMediaPicker.Merge(new[] { article, image }, new[] { draft });

            Assert.AreEqual(2, merged.Count);
            Assert.AreEqual("draft", merged[0].Source);
            Assert.AreEqual("same-id", merged[0].MediaId);
            Assert.AreEqual("image-id", merged[1].MediaId);
        }
    }
}
