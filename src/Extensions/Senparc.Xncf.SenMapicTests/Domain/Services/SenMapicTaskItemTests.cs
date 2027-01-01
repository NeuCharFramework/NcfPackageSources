using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.SenMapic;
using Senparc.Xncf.SenMapic.Domain.SiteMap;
using System;

namespace Senparc.Xncf.SenMapicTests.Domain.Services
{
    [TestClass]
    public class SenMapicTaskItemTests
    {
        [TestMethod]
        public void Constructor_MapsCrawlMetadataWithoutPersistingPageContent()
        {
            var crawlTime = new DateTime(2026, 12, 31, 10, 0, 0, DateTimeKind.Utc);
            var task = new SenMapicTask("manual", "https://example.com", 1, 1, 0, 1);
            var urlData = new UrlData(
                "https://example.com/",
                0,
                "<html><title>Example</title><body>Page text</body></html>",
                "<title>Example</title>",
                200,
                1.5,
                null,
                125,
                null)
            {
                CrawlTime = crawlTime
            };

            var item = new SenMapicTaskItem(task, urlData, includeHtml: false);

            Assert.AreEqual(crawlTime, item.CrawlTime);
            Assert.AreEqual(1536L, item.PageSize);
            Assert.AreEqual(125, item.ResponseMillionSeconds);
            Assert.AreEqual(200, item.StatusCode);
            Assert.AreEqual("Example", item.Title);
            Assert.IsNull(item.Html);
            Assert.IsNull(item.TitleHtml);
            Assert.IsNull(item.MarkDownHtmlContent);
        }
    }
}
