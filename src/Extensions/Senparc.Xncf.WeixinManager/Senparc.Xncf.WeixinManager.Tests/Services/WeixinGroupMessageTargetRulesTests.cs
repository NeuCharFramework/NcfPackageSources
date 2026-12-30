using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinGroupMessageTargetRulesTests
    {
        [TestMethod]
        public void NormalizeTargetType_RecognizesOfficialAudienceModes()
        {
            Assert.AreEqual("all", WeixinGroupMessageTargetRules.NormalizeTargetType("ALL"));
            Assert.AreEqual("tag", WeixinGroupMessageTargetRules.NormalizeTargetType(" tag "));
            Assert.AreEqual("openid", WeixinGroupMessageTargetRules.NormalizeTargetType("OpenID"));
        }

        [TestMethod]
        public void NormalizeOpenIds_DeduplicatesFakeOperatorInput()
        {
            var openIds = WeixinGroupMessageTargetRules.NormalizeOpenIds(
                "open-1, open-2\nopen-1;open-3");

            CollectionAssert.AreEqual(new[] { "open-1", "open-2", "open-3" }, openIds.ToArray());
        }

        [TestMethod]
        public void NormalizeOpenIds_RejectsOfficialMinimumAndMaximumViolations()
        {
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinGroupMessageTargetRules.NormalizeOpenIds("only-one"));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinGroupMessageTargetRules.NormalizeOpenIds(
                    string.Join(",", System.Linq.Enumerable.Range(1, 10001).Select(z => $"open-{z}"))));
        }

        [TestMethod]
        public void NormalizeClientMessageId_EnforcesOfficialLength()
        {
            Assert.AreEqual("client-1", WeixinGroupMessageTargetRules.NormalizeClientMessageId(" client-1 "));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinGroupMessageTargetRules.NormalizeClientMessageId(new string('x', 33)));
        }
    }
}
