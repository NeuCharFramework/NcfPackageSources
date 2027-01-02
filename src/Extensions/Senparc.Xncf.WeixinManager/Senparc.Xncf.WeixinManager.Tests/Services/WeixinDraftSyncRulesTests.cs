using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinDraftSyncRulesTests
    {
        [TestMethod]
        public void ShouldUpdateExistingDraft_ReturnsTrueWhenRemoteMediaIdExists()
        {
            Assert.IsTrue(WeixinDraftSyncRules.ShouldUpdateExistingDraft("draft-media-1"));
        }

        [TestMethod]
        public void ShouldUpdateExistingDraft_ReturnsFalseWhenRemoteMediaIdIsMissing()
        {
            Assert.IsFalse(WeixinDraftSyncRules.ShouldUpdateExistingDraft(null));
            Assert.IsFalse(WeixinDraftSyncRules.ShouldUpdateExistingDraft(""));
            Assert.IsFalse(WeixinDraftSyncRules.ShouldUpdateExistingDraft("   "));
        }

        [TestMethod]
        public void ResolveRemoteMediaId_PrefersTheFirstNonEmptyGroupValue()
        {
            var mediaId = WeixinDraftSyncRules.ResolveRemoteMediaId(new[] { null, "  ", "draft-media-9", "other" });

            Assert.AreEqual("draft-media-9", mediaId);
        }
    }
}
