using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinCallbackCheckRulesTests
    {
        [TestMethod]
        public void Normalize_AcceptsOfficialActionAndOperatorValues()
        {
            Assert.AreEqual("all", WeixinCallbackCheckRules.NormalizeAction("ALL"));
            Assert.AreEqual("dns", WeixinCallbackCheckRules.NormalizeAction("dns"));
            Assert.AreEqual("DEFAULT", WeixinCallbackCheckRules.NormalizeOperator("default"));
            Assert.AreEqual("UNICOM", WeixinCallbackCheckRules.NormalizeOperator("UNICOM"));
        }

        [TestMethod]
        public void Normalize_RejectsUnknownFakeActionOrOperator()
        {
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinCallbackCheckRules.NormalizeAction("trace"));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinCallbackCheckRules.NormalizeOperator("CMCC"));
        }
    }
}
