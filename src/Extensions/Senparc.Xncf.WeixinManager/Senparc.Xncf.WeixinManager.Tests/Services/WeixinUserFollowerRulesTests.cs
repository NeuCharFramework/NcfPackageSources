using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinUserFollowerRulesTests
    {
        [TestMethod]
        public void ShouldFetchNextFollowerPage_StopsOnLastPartialPageEvenWhenNextOpenIdIsPresent()
        {
            Assert.IsFalse(WeixinUserFollowerRules.ShouldFetchNextFollowerPage(
                12, "openid-last", null));
            Assert.IsFalse(WeixinUserFollowerRules.ShouldFetchNextFollowerPage(
                0, "openid-last", "openid-last"));
            Assert.IsFalse(WeixinUserFollowerRules.ShouldFetchNextFollowerPage(
                10000, "", "openid-9999"));
            Assert.IsFalse(WeixinUserFollowerRules.ShouldFetchNextFollowerPage(
                10000, "openid-10000", "openid-10000"));
        }

        [TestMethod]
        public void ShouldFetchNextFollowerPage_ContinuesWhenAFullPageHasANewCursor()
        {
            Assert.IsTrue(WeixinUserFollowerRules.ShouldFetchNextFollowerPage(
                10000, "openid-10000", null));
        }

        [TestMethod]
        public void ShouldFetchNextFollowerPage_StopsWhenFetchedCountReachesRemoteTotal()
        {
            Assert.IsFalse(WeixinUserFollowerRules.ShouldFetchNextFollowerPage(
                10000, "openid-10000", null, fetchedCount: 23000, total: 23000));
            Assert.IsTrue(WeixinUserFollowerRules.ShouldFetchNextFollowerPage(
                10000, "openid-10000", null, fetchedCount: 10000, total: 23000));
        }
    }
}