using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinMiniProgramLinkTests
    {
        [TestMethod]
        public void UrlLinkRequestNormalizesSupportedInputs()
        {
            var request = WeixinMiniProgramService.ValidateLinkRequest(
                "url-link",
                " pages/index/index ",
                "?id=123",
                null,
                "RELEASE",
                true,
                null);

            Assert.AreEqual(WeixinMiniProgramLinkType.UrlLink, request.LinkType);
            Assert.AreEqual("pages/index/index", request.Path);
            Assert.AreEqual("id=123", request.Query);
            Assert.AreEqual("release", request.EnvironmentVersion);
            Assert.IsTrue(request.IsPermanent);
        }

        [TestMethod]
        public void TemporaryUrlSchemeRequiresFutureExpiration()
        {
            var expiresAt = DateTimeOffset.UtcNow.AddHours(1);
            var request = WeixinMiniProgramService.ValidateLinkRequest(
                "Scheme",
                "pages/order/detail",
                "id=123",
                null,
                "trial",
                false,
                expiresAt);

            Assert.AreEqual(WeixinMiniProgramLinkType.Scheme, request.LinkType);
            Assert.AreEqual(expiresAt.UtcDateTime, request.ExpiresAtUtc.Value.UtcDateTime);

            Assert.ThrowsException<ArgumentException>(() =>
                WeixinMiniProgramService.ValidateLinkRequest(
                    "Scheme",
                    "pages/order/detail",
                    null,
                    null,
                    "trial",
                    false,
                    null));
        }

        [TestMethod]
        public void ShortLinkRequiresReleaseAndTitleAndOwnsExpiration()
        {
            var request = WeixinMiniProgramService.ValidateLinkRequest(
                "ShortLink",
                "pages/index/index",
                "source=admin",
                "Open the app",
                "release",
                false,
                null);

            Assert.AreEqual(WeixinMiniProgramLinkType.ShortLink, request.LinkType);
            Assert.IsFalse(request.IsPermanent);

            Assert.ThrowsException<ArgumentException>(() =>
                WeixinMiniProgramService.ValidateLinkRequest(
                    "ShortLink",
                    "pages/index/index",
                    null,
                    null,
                    "release",
                    false,
                    null));
            Assert.ThrowsException<ArgumentException>(() =>
                WeixinMiniProgramService.ValidateLinkRequest(
                    "ShortLink",
                    "pages/index/index",
                    null,
                    "Open the app",
                    "trial",
                    false,
                    null));
            Assert.ThrowsException<ArgumentException>(() =>
                WeixinMiniProgramService.ValidateLinkRequest(
                    "ShortLink",
                    "pages/index/index",
                    null,
                    "Open the app",
                    "release",
                    false,
                    DateTimeOffset.UtcNow.AddHours(1)));
        }

        [TestMethod]
        public void LinkPathAndQueryRejectUnsafeSeparators()
        {
            Assert.ThrowsException<ArgumentException>(() =>
                WeixinMiniProgramService.ValidateLinkRequest(
                    "UrlLink",
                    "/pages/index/index",
                    null,
                    null,
                    "release",
                    true,
                    null));
            Assert.ThrowsException<ArgumentException>(() =>
                WeixinMiniProgramService.ValidateLinkRequest(
                    "UrlLink",
                    "pages/index/index?x=1",
                    null,
                    null,
                    "release",
                    true,
                    null));
            Assert.ThrowsException<ArgumentException>(() =>
                WeixinMiniProgramService.ValidateLinkRequest(
                    "UrlLink",
                    "pages/index/index",
                    "x=1#fragment",
                    null,
                    "release",
                    true,
                    null));
        }
    }
}
