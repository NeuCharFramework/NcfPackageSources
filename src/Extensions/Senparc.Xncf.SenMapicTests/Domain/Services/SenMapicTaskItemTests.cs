using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.SenMapic;
using Senparc.Xncf.SenMapic.Areas.Admin.Pages.SenMapic;
using Senparc.Xncf.SenMapic.Domain.SiteMap;
using Senparc.Xncf.SenMapic.Domain.Services;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;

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

        [TestMethod]
        public void ManualCrawlProgress_ExposesItemsBeforeCompletion()
        {
            var progress = new ManualCrawlProgress(Guid.NewGuid().ToString("N"));
            var urlData = new UrlData(
                "https://example.com/",
                0,
                "<html><title>Example</title></html>",
                "<title>Example</title>",
                200,
                1.5,
                null,
                125,
                null);

            progress.AddItem(urlData);

            var running = JsonSerializer.SerializeToElement(
                progress.ToResponse(),
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
            Assert.AreEqual("Running", running.GetProperty("status").GetString());
            Assert.AreEqual("https://example.com/", running.GetProperty("items")[0].GetProperty("url").GetString());

            progress.Complete();

            var completed = JsonSerializer.SerializeToElement(
                progress.ToResponse(),
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
            Assert.AreEqual("Completed", completed.GetProperty("status").GetString());
            Assert.AreEqual(1, completed.GetProperty("items").GetArrayLength());
        }

        [TestMethod]
        public void ManualCrawlProgress_ControlsEngineAndKeepsPartialResultsWhenStopped()
        {
            var progress = new ManualCrawlProgress(Guid.NewGuid().ToString("N"));
            var engine = new SenMapicEngine(null, new[] { "https://example.com" });
            progress.SetEngine(engine);
            progress.AddItem(new UrlData("https://example.com/", 0, "", "", 200, 1, null, 10, null));

            Assert.IsTrue(progress.Pause());
            Assert.AreEqual("Paused", JsonSerializer.SerializeToElement(progress.ToResponse()).GetProperty("status").GetString());
            Assert.IsTrue(progress.Resume());
            Assert.AreEqual("Running", JsonSerializer.SerializeToElement(progress.ToResponse()).GetProperty("status").GetString());

            Assert.IsTrue(progress.Stop());
            progress.Complete(stopped: true);

            var stopped = JsonSerializer.SerializeToElement(progress.ToResponse());
            Assert.AreEqual("Stopped", stopped.GetProperty("status").GetString());
            Assert.AreEqual(1, stopped.GetProperty("items").GetArrayLength());
        }

        [TestMethod]
        public void TaskLiveProgress_ExposesCollectedPagesAndElapsedTime()
        {
            var engine = new SenMapicEngine(null, new[] { "https://example.com" });
            var progress = new SenMapicTaskLiveProgress(engine);
            var urlData = new UrlData(
                "https://example.com/live",
                1,
                "<html><title>Live</title></html>",
                "<title>Live</title>",
                200,
                2,
                "https://example.com/",
                80,
                null)
            {
                CrawlTime = DateTime.UtcNow,
                CrawlDurationMilliseconds = 95
            };

            progress.AddItem(urlData);

            var response = JsonSerializer.SerializeToElement(
                progress.ToResponse(),
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
            Assert.IsTrue(response.GetProperty("elapsedMilliseconds").GetInt64() >= 0);
            Assert.AreEqual(1, response.GetProperty("items").GetArrayLength());
            Assert.AreEqual("https://example.com/live", response.GetProperty("items")[0].GetProperty("url").GetString());
            Assert.AreEqual(80, response.GetProperty("items")[0].GetProperty("responseTimeMilliseconds").GetInt32());
            Assert.AreEqual(2048, response.GetProperty("items")[0].GetProperty("sizeBytes").GetInt64());
        }

        [TestMethod]
        public async Task ReadAllBytesAsync_StopsWhenTheResponseBodyNeverFinishes()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

            try
            {
                await SenMapicUtility.ReadAllBytesAsync(new BlockingReadStream(), timeout.Token);
                Assert.Fail("A stalled response body must honor cancellation.");
            }
            catch (OperationCanceledException)
            {
            }
        }

        private sealed class BlockingReadStream : Stream
        {
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

            public override void Flush() => throw new NotSupportedException();
            public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                return 0;
            }
        }
    }
}
