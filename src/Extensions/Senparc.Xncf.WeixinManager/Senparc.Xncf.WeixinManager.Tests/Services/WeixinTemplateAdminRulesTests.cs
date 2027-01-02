using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinTemplateAdminRulesTests
    {
        [TestMethod]
        public void NormalizeShortId_AcceptsOfficialTemplateLibraryIds()
        {
            Assert.AreEqual("TM00015", WeixinTemplateAdminRules.NormalizeShortId(" TM00015 "));
            Assert.AreEqual("OPENTM207791277", WeixinTemplateAdminRules.NormalizeShortId("OPENTM207791277"));
        }

        [TestMethod]
        public void NormalizeShortId_RejectsEmptyOrUnsafeFakeIds()
        {
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinTemplateAdminRules.NormalizeShortId(" "));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinTemplateAdminRules.NormalizeShortId("TM 00015"));
        }

        [TestMethod]
        public void NormalizeTemplateId_RejectsMissingPrivateTemplateId()
        {
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinTemplateAdminRules.NormalizeTemplateId(null));
        }

        [TestMethod]
        public void NormalizeIndustry_AcceptsOfficialCodesAndRejectsSuccessSentinel()
        {
            Assert.AreEqual(1, WeixinTemplateAdminRules.NormalizeIndustry(1));
            Assert.AreEqual(41, WeixinTemplateAdminRules.NormalizeIndustry(41));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinTemplateAdminRules.NormalizeIndustry(42));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinTemplateAdminRules.NormalizeIndustry(0));
        }
    }
}
