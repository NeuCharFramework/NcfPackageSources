/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinPaymentOrderServiceTests.cs
    File description: Focused validation tests for merchant order operations.

    Created by: Senparc - 20261226

----------------------------------------------------------------*/

using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Payment
{
    [TestClass]
    public class WeixinPaymentOrderServiceTests
    {
        [TestMethod]
        public void QueryRequiresExactlyOneOrderIdentifier()
        {
            var missing = WeixinPaymentOrderService.ValidateOrderQuery(null, null);
            var both = WeixinPaymentOrderService.ValidateOrderQuery("wx-transaction", "merchant-order");

            Assert.IsFalse(missing.IsValid);
            Assert.AreEqual("ORDER_IDENTIFIER_REQUIRED", missing.ErrorCode);
            Assert.IsFalse(both.IsValid);
            Assert.AreEqual("ORDER_IDENTIFIER_REQUIRED", both.ErrorCode);
        }

        [TestMethod]
        public void QueryRejectsOversizedIdentifier()
        {
            var validation = WeixinPaymentOrderService.ValidateOrderQuery(
                new string('x', 65), null);

            Assert.IsFalse(validation.IsValid);
            Assert.AreEqual("ORDER_IDENTIFIER_TOO_LONG", validation.ErrorCode);
        }

        [TestMethod]
        public void CloseRequiresMerchantOrderNumber()
        {
            var missing = WeixinPaymentOrderService.ValidateCloseOrder(" ");
            var valid = WeixinPaymentOrderService.ValidateCloseOrder(" merchant-order ");

            Assert.IsFalse(missing.IsValid);
            Assert.AreEqual("MERCHANT_ORDER_REQUIRED", missing.ErrorCode);
            Assert.IsTrue(valid.IsValid);
        }
    }
}
