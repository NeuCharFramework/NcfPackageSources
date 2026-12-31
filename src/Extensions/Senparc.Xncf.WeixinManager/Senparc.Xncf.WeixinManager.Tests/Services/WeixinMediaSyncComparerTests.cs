using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System.Linq;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinMediaSyncComparerTests
    {
        [TestMethod]
        public void ComparePageMarksTheFourSyncStates()
        {
            var remote = new[]
            {
                new WeixinMediaItem("media-synced", "image", "logo.png", "https://example.com/logo.png", 30),
                new WeixinMediaItem("media-diff", "image", "banner.png", "https://example.com/banner.png", 20),
                new WeixinMediaItem("media-remote", "image", "new.png", "https://example.com/new.png", 10)
            };
            var local = new[]
            {
                new WeixinMediaLocalSnapshot(1, "media-synced", "image", "logo.png", "https://example.com/logo.png", "1/a.png", true),
                new WeixinMediaLocalSnapshot(2, "media-diff", "image", "old-banner.png", "https://example.com/banner.png", "1/b.png", true),
                new WeixinMediaLocalSnapshot(3, "media-local", "image", "orphan.png", "https://example.com/orphan.png", "1/c.png", true)
            };

            var compared = WeixinMediaSyncComparer.ComparePage(
                remote, local, new[] { "media-synced", "media-diff", "media-remote" }, true);

            Assert.AreEqual(WeixinMediaSyncStates.Synced, compared.Single(z => z.MediaId == "media-synced").SyncState);
            Assert.AreEqual(WeixinMediaSyncStates.Different, compared.Single(z => z.MediaId == "media-diff").SyncState);
            Assert.AreEqual(WeixinMediaSyncStates.RemoteOnly, compared.Single(z => z.MediaId == "media-remote").SyncState);
            Assert.AreEqual(WeixinMediaSyncStates.LocalOnly, compared.Single(z => z.MediaId == "media-local").SyncState);
        }

        [TestMethod]
        public void MissingLocalFileIsTreatedAsDifferent()
        {
            var remote = new WeixinMediaItem("media-1", "image", "logo.png", "https://example.com/logo.png", 1);
            var local = new WeixinMediaLocalSnapshot(
                8, "media-1", "image", "logo.png", "https://example.com/logo.png", null, false);

            Assert.AreEqual(
                WeixinMediaSyncStates.Different,
                WeixinMediaSyncComparer.ResolveState(remote, local));
        }

        [TestMethod]
        public void DetectContentTypeRecognizesPngHeader()
        {
            var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            Assert.AreEqual("image/png", WeixinOfficialMediaStore.DetectContentType(png));
        }
    }
}
