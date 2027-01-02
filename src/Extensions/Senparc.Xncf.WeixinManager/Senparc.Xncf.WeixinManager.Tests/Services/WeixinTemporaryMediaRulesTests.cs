using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinTemporaryMediaRulesTests
    {
        [TestMethod]
        public void NormalizeType_AcceptsOfficialTemporaryMediaTypes()
        {
            Assert.AreEqual("image", WeixinTemporaryMediaRules.NormalizeType("IMAGE"));
            Assert.AreEqual("voice", WeixinTemporaryMediaRules.NormalizeType("voice"));
            Assert.AreEqual("video", WeixinTemporaryMediaRules.NormalizeType("video"));
            Assert.AreEqual("thumb", WeixinTemporaryMediaRules.NormalizeType("thumb"));
        }

        [TestMethod]
        public void ValidateUpload_RejectsUnsupportedTypeOrOversizedFakeFile()
        {
            WeixinTemporaryMediaRules.ValidateUpload("image", "cover.jpg", 1024);
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinTemporaryMediaRules.NormalizeType("news"));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinTemporaryMediaRules.ValidateUpload("thumb", "thumb.jpg", 70 * 1024));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinTemporaryMediaRules.ValidateUpload("voice", "voice.amr", 3 * 1024 * 1024));
        }

        [TestMethod]
        public void RequireMediaId_RejectsMissingTemporaryMediaId()
        {
            Assert.AreEqual("media-1", WeixinTemporaryMediaRules.RequireMediaId(" media-1 "));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinTemporaryMediaRules.RequireMediaId(" "));
        }
    }
}
