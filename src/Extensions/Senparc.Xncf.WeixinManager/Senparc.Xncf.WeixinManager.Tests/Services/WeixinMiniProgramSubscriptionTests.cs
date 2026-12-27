using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinMiniProgramSubscriptionTests
    {
        [TestMethod]
        public void SubscriptionDataIsNormalizedAndRetainedAsAnObject()
        {
            var message = WeixinMiniProgramService.ValidateSubscriptionMessage(
                "  user-openid  ",
                "  template-id  ",
                " pages/index/index ",
                """{"thing1":{"value":"hello","color":"#173177"}}""");

            Assert.AreEqual("user-openid", message.OpenId);
            Assert.AreEqual("template-id", message.TemplateId);
            Assert.AreEqual("pages/index/index", message.Page);
            Assert.AreEqual("hello", ((JObject)message.Data["thing1"])["value"]?.ToObject<string>());
        }

        [TestMethod]
        public void SubscriptionDataRejectsMalformedOrIncompleteFields()
        {
            Assert.ThrowsException<ArgumentException>(() =>
                WeixinMiniProgramService.ValidateSubscriptionMessage(
                    "openid", "template", null, "{not-json}"));
            Assert.ThrowsException<ArgumentException>(() =>
                WeixinMiniProgramService.ValidateSubscriptionMessage(
                    "openid", "template", null, """{"thing1":"hello"}"""));
            Assert.ThrowsException<ArgumentException>(() =>
                WeixinMiniProgramService.ValidateSubscriptionMessage(
                    "openid", "template", null, """{"thing1":{"value":" "}}"""));
        }

        [TestMethod]
        public void SubscriptionMessageRequiresRecipientAndTemplate()
        {
            Assert.ThrowsException<ArgumentException>(() =>
                WeixinMiniProgramService.ValidateSubscriptionMessage(
                    " ", "template", null, """{"thing1":{"value":"hello"}}"""));
            Assert.ThrowsException<ArgumentException>(() =>
                WeixinMiniProgramService.ValidateSubscriptionMessage(
                    "openid", " ", null, """{"thing1":{"value":"hello"}}"""));
        }

        [TestMethod]
        public void SubscriptionPageValidationRejectsOversizedInput()
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                WeixinMiniProgramService.ValidateSubscriptionMessage(
                    new string('o', 129),
                    "template",
                    null,
                    """{"thing1":{"value":"hello"}}"""));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                WeixinMiniProgramService.ValidateSubscriptionMessage(
                    "openid",
                    "template",
                    new string('p', 513),
                    """{"thing1":{"value":"hello"}}"""));
        }
    }
}
