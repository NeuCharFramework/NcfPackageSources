using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinOfficialSubscribeRulesTests
    {
        [TestMethod]
        public void RequireKeywords_AcceptsTwoToFiveDistinctOfficialIds()
        {
            CollectionAssert.AreEqual(
                new[] { 3, 5, 4 },
                WeixinOfficialSubscribeRules.RequireKeywords(new[] { 3, 5, 4 }));
        }

        [TestMethod]
        public void RequireKeywords_RejectsTooFewDuplicateOrEmptyFakeIds()
        {
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinOfficialSubscribeRules.RequireKeywords(new[] { 1 }));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinOfficialSubscribeRules.RequireKeywords(new[] { 1, 1 }));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinOfficialSubscribeRules.RequireKeywords(Array.Empty<int>()));
        }

        [TestMethod]
        public void RequireSceneDesc_TrimsAndRejectsOverlongFakeText()
        {
            Assert.AreEqual("物流到货", WeixinOfficialSubscribeRules.RequireSceneDesc(" 物流到货 "));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinOfficialSubscribeRules.RequireSceneDesc("这是一段超过十五个字的服务场景描述文本"));
        }

        [TestMethod]
        public void RequireSend_RejectsMissingOpenIdOrEmptyFieldValues()
        {
            WeixinOfficialSubscribeRules.RequireSend("openid-1", "tmpl-1", "{\"thing1\":{\"value\":\"已发货\"}}");
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinOfficialSubscribeRules.RequireSend(" ", "tmpl-1", "{\"thing1\":{\"value\":\"已发货\"}}"));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinOfficialSubscribeRules.RequireSend("openid-1", "tmpl-1", "{\"thing1\":{\"value\":\"\"}}"));
        }
    }
}
