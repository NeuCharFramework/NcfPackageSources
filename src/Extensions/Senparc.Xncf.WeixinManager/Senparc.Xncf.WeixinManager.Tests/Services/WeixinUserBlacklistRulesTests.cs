using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinUserBlacklistRulesTests
    {
        [TestMethod]
        public void NormalizeOpenIds_RemovesEmptyValuesAndDuplicatesFromFakeUsers()
        {
            var result = WeixinUserBlacklistRules.NormalizeOpenIds(
                new[] { " open-1 ", "", "open-1", "open-2", "  " });

            CollectionAssert.AreEqual(new[] { "open-1", "open-2" }, result.ToArray());
        }

        [TestMethod]
        public void ChunkOpenIds_RespectsOfficialBlacklistBatchLimitForFakeUsers()
        {
            var openIds = Enumerable.Range(1, 45).Select(id => $"open-{id}");

            var batches = WeixinUserBlacklistRules.ChunkOpenIds(openIds);

            Assert.AreEqual(3, batches.Count);
            Assert.AreEqual(20, batches[0].Count);
            Assert.AreEqual(20, batches[1].Count);
            Assert.AreEqual(5, batches[2].Count);
            Assert.AreEqual("open-41", batches[2][0]);
        }

        [TestMethod]
        public void ChunkOpenIds_RejectsWhenFakeSelectionHasNoUsers()
        {
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinUserBlacklistRules.ChunkOpenIds(Array.Empty<string>()));
        }

        [TestMethod]
        public void NormalizeOpenIds_RejectsOverlongOpenIdFromFakeInput()
        {
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinUserBlacklistRules.NormalizeOpenIds(new[] { new string('x', 65) }));
        }

        [TestMethod]
        public void ParseOpenIdText_SplitsFakeOpenIdsFromMixedSeparators()
        {
            var result = WeixinUserBlacklistRules.ParseOpenIdText("open-1, open-2\nopen-3;open-1");

            CollectionAssert.AreEqual(new[] { "open-1", "open-2", "open-3" }, result.ToArray());
        }

        [TestMethod]
        public void ShouldFetchNextBlacklistPage_StopsOnLastPartialPageEvenWhenNextOpenIdIsPresent()
        {
            Assert.IsFalse(WeixinUserBlacklistRules.ShouldFetchNextBlacklistPage(
                3, "openid-last", null));
            Assert.IsFalse(WeixinUserBlacklistRules.ShouldFetchNextBlacklistPage(
                0, "openid-last", "openid-last"));
            Assert.IsFalse(WeixinUserBlacklistRules.ShouldFetchNextBlacklistPage(
                1000, "", "openid-999"));
            Assert.IsFalse(WeixinUserBlacklistRules.ShouldFetchNextBlacklistPage(
                1000, "openid-1000", "openid-1000"));
        }

        [TestMethod]
        public void ShouldFetchNextBlacklistPage_ContinuesWhenAFullPageHasANewCursor()
        {
            Assert.IsTrue(WeixinUserBlacklistRules.ShouldFetchNextBlacklistPage(
                1000, "openid-1000", null));
        }

        [TestMethod]
        public void ShouldFetchNextBlacklistPage_StopsWhenFetchedCountReachesRemoteTotal()
        {
            Assert.IsFalse(WeixinUserBlacklistRules.ShouldFetchNextBlacklistPage(
                1000, "openid-1000", null, fetchedCount: 1000, total: 1000));
            Assert.IsTrue(WeixinUserBlacklistRules.ShouldFetchNextBlacklistPage(
                1000, "openid-1000", null, fetchedCount: 1000, total: 23000));
        }

        [TestMethod]
        public void HasLocalKeywordFilter_IgnoresBlankInputForLocalBlacklistQuery()
        {
            Assert.IsFalse(WeixinUserBlacklistRules.HasLocalKeywordFilter(null));
            Assert.IsFalse(WeixinUserBlacklistRules.HasLocalKeywordFilter(""));
            Assert.IsFalse(WeixinUserBlacklistRules.HasLocalKeywordFilter("   "));
            Assert.IsTrue(WeixinUserBlacklistRules.HasLocalKeywordFilter(" open-1 "));
        }
    }
}
