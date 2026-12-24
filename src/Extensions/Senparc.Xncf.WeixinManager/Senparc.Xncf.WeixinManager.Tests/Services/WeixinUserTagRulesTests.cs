using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinUserTagRulesTests
    {
        [TestMethod]
        public void NormalizeTagName_TrimsFakeOperatorInput()
        {
            Assert.AreEqual("VIP 用户", WeixinUserTagRules.NormalizeTagName("  VIP 用户  "));
        }

        [TestMethod]
        public void NormalizeTagName_RejectsEmptyOrOverlongNames()
        {
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinUserTagRules.NormalizeTagName("   "));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinUserTagRules.NormalizeTagName(new string('x', 31)));
        }

        [TestMethod]
        public void NormalizeOpenIds_RemovesEmptyValuesAndDuplicatesFromFakeUsers()
        {
            var result = WeixinUserTagRules.NormalizeOpenIds(
                new[] { " open-1 ", "", "open-1", "open-2", "  " });

            CollectionAssert.AreEqual(new[] { "open-1", "open-2" }, result.ToArray());
        }

        [TestMethod]
        public void ChunkOpenIds_RespectsOfficialBatchLimitForFakeUsers()
        {
            var openIds = Enumerable.Range(1, 205).Select(id => $"open-{id}");

            var batches = WeixinUserTagRules.ChunkOpenIds(openIds);

            Assert.AreEqual(3, batches.Count);
            Assert.AreEqual(100, batches[0].Count);
            Assert.AreEqual(100, batches[1].Count);
            Assert.AreEqual(5, batches[2].Count);
            Assert.AreEqual("open-201", batches[2][0]);
        }

        [TestMethod]
        public void ChunkOpenIds_RejectsWhenFakeSelectionHasNoUsers()
        {
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinUserTagRules.ChunkOpenIds(Array.Empty<string>()));
        }
    }
}
