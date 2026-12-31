using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinAccountLookupRulesTests
    {
        [TestMethod]
        public void NormalizePaging_KeepsSearchableBoundsForLargeFollowerLists()
        {
            Assert.AreEqual(1, WeixinAccountLookupRules.NormalizePageIndex(0));
            Assert.AreEqual(3, WeixinAccountLookupRules.NormalizePageIndex(3));
            Assert.AreEqual(20, WeixinAccountLookupRules.NormalizePageSize(0));
            Assert.AreEqual(50, WeixinAccountLookupRules.NormalizePageSize(200));
            Assert.AreEqual("openid-keyword", WeixinAccountLookupRules.NormalizeKeyword("  openid-keyword  "));
        }
    }
}
