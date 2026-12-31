using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinKfHeadimgRulesTests
    {
        [TestMethod]
        public void Validate_AcceptsJpegAndPngWithinOfficialSize()
        {
            WeixinKfHeadimgRules.Validate("agent.jpg", 120_000);
            WeixinKfHeadimgRules.Validate("agent.PNG", 80_000);
        }

        [TestMethod]
        public void Validate_RejectsUnsupportedTypeOrOversizedFakeFile()
        {
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinKfHeadimgRules.Validate("agent.gif", 120_000));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinKfHeadimgRules.Validate("agent.jpg", WeixinKfHeadimgRules.MaxBytes + 1));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinKfHeadimgRules.Validate("agent.jpg", 0));
        }
    }
}
