using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinCustomerServiceDeskRulesTests
    {
        [TestMethod]
        public void CustomMessageWindow_UsesLatestUserInteractionWithinFortyEightHours()
        {
            var now = new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);
            var recent = now.AddHours(-10);
            var expired = now.AddHours(-49);

            Assert.IsTrue(WeixinCustomerServiceDeskRules.CanSendCustomMessage(recent, now));
            Assert.IsFalse(WeixinCustomerServiceDeskRules.CanSendCustomMessage(expired, now));
            Assert.IsFalse(WeixinCustomerServiceDeskRules.CanSendCustomMessage(null, now));
            Assert.AreEqual(recent, WeixinCustomerServiceDeskRules.LatestInteraction(expired, recent));
            Assert.AreEqual("openid-1", WeixinCustomerServiceDeskRules.NormalizeOpenId(" openid-1 "));
        }

        [TestMethod]
        public void AssigneeFilter_TreatsZeroAsUnfiltered()
        {
            Assert.IsNull(WeixinCustomerServiceDeskRules.NormalizeAssigneeFilter(0));
            Assert.IsNull(WeixinCustomerServiceDeskRules.NormalizeAssigneeFilter(null));
            Assert.AreEqual(8, WeixinCustomerServiceDeskRules.NormalizeAssigneeFilter(8));
        }
    }
}
