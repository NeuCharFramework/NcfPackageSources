using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinPaymentLookupRulesTests
    {
        [TestMethod]
        public void MatchesKeyword_FindsTradeRefundAndTransactionNumbers()
        {
            Assert.IsTrue(WeixinPaymentLookupRules.MatchesKeyword(
                "wx-100", "out-100", "refund-9", "rid-9", "100"));
            Assert.IsTrue(WeixinPaymentLookupRules.MatchesKeyword(
                "wx-100", "out-100", "refund-9", "rid-9", "refund"));
            Assert.IsFalse(WeixinPaymentLookupRules.MatchesKeyword(
                "wx-100", "out-100", "refund-9", "rid-9", "missing"));
            Assert.IsTrue(WeixinPaymentLookupRules.MatchesKeyword(
                "wx-100", "out-100", "refund-9", "rid-9", ""));
        }
    }
}
