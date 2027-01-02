using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.SenMapic.Domain.Services;
using System.Linq;

namespace Senparc.Xncf.SenMapicTests.Domain.Services
{
    [TestClass]
    public class SenMapicContentCompressorTests
    {
        [TestMethod]
        public void ExtractPageText_RemovesChromeScriptsHiddenContentAndDecorativeImages()
        {
            const string html = """
                <html><body>
                <header>Repeated site header</header>
                <nav>Navigation links</nav>
                <main>
                    <h1>Product guide</h1>
                    <p>Useful product information.</p>
                    <div class="cookie-consent">Cookie prompt</div>
                    <div hidden>Hidden instructions</div>
                    <script>window.secret = 'ignore this';</script>
                    <img src="/logo.png" alt="logo">
                    <img src="/diagram.png" alt="Architecture diagram showing two services">
                </main>
                <footer>Repeated site footer</footer>
                </body></html>
                """;

            var text = SenMapicContentCompressor.ExtractPageText(html);

            StringAssert.Contains(text, "Product guide");
            StringAssert.Contains(text, "Useful product information.");
            StringAssert.Contains(text, "Architecture diagram showing two services");
            Assert.IsFalse(text.Contains("Repeated site header"));
            Assert.IsFalse(text.Contains("Navigation links"));
            Assert.IsFalse(text.Contains("Cookie prompt"));
            Assert.IsFalse(text.Contains("Hidden instructions"));
            Assert.IsFalse(text.Contains("window.secret"));
            Assert.IsFalse(text.Contains("logo"));
        }

        [TestMethod]
        public void Compress_DeduplicatesCommonTextAndPrioritizesQuestionRelevantPages()
        {
            var pages = SenMapicContentCompressor.Compress(
                new[]
                {
                    new SenMapicContentSource
                    {
                        Url = "https://example.com/about",
                        Title = "About",
                        Html = "<main><p>Shared company introduction</p><p>Company history and team background</p></main>",
                        StatusCode = 200
                    },
                    new SenMapicContentSource
                    {
                        Url = "https://example.com/pricing",
                        Title = "Pricing and plans",
                        Html = "<main><p>Shared company introduction</p><p>Pricing plans include monthly and annual billing</p></main>",
                        StatusCode = 200
                    }
                },
                "What are the pricing plans?",
                maxPages: 1);

            Assert.AreEqual(1, pages.Count);
            Assert.AreEqual("https://example.com/pricing", pages[0].Url);
            Assert.IsTrue(pages[0].Text.Contains("Pricing plans", System.StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(pages[0].Text.Contains("Shared company introduction", System.StringComparison.OrdinalIgnoreCase));
            Assert.IsTrue(pages[0].CharacterCount <= 12000);
        }

        [TestMethod]
        public void Compress_UsesMarkdownWhenRawHtmlWasNotStored()
        {
            var pages = SenMapicContentCompressor.Compress(
                new[]
                {
                    new SenMapicContentSource
                    {
                        Url = "https://example.com/guide",
                        Title = "Guide",
                        Markdown = "# Guide\n\nThe setup requires two steps.\n\n![logo](/logo.png)",
                        StatusCode = 200
                    }
                },
                "setup");

            Assert.AreEqual(1, pages.Count);
            StringAssert.Contains(pages.Single().Text, "The setup requires two steps.");
            Assert.IsFalse(pages.Single().Text.Contains("logo.png"));
        }

        [TestMethod]
        public void ManualCrawlStore_OnlyExposesCompletedRunsToTheirOwner()
        {
            var runId = System.Guid.NewGuid().ToString("N");
            SenMapicManualCrawlContentStore.Start(runId, 101);
            try
            {
                Assert.IsFalse(SenMapicManualCrawlContentStore.TryGetPages(runId, 101, out _));
                SenMapicManualCrawlContentStore.Complete(runId);

                Assert.IsTrue(SenMapicManualCrawlContentStore.TryGetPages(runId, 101, out _));
                Assert.IsFalse(SenMapicManualCrawlContentStore.TryGetPages(runId, 202, out _));
            }
            finally
            {
                SenMapicManualCrawlContentStore.Remove(runId);
            }
        }
    }
}
