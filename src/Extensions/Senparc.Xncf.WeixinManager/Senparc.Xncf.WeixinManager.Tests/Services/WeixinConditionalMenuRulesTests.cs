using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinConditionalMenuRulesTests
    {
        [TestMethod]
        public void RequireMatchRule_AcceptsTagOrRegionFromFakeInput()
        {
            var rule = WeixinConditionalMenuRules.RequireMatchRule(
                tagId: "2", sex: null, country: null, province: null, city: null,
                clientPlatformType: null, language: null);

            Assert.AreEqual("2", rule.TagId);
        }

        [TestMethod]
        public void RequireMatchRule_RejectsEmptyFakeMatchRule()
        {
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinConditionalMenuRules.RequireMatchRule(
                    null, " ", null, null, null, null, null));
        }

        [TestMethod]
        public void RequireMenuId_RejectsMissingConditionalMenuId()
        {
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinConditionalMenuRules.RequireMenuId(""));
        }
    }
}
