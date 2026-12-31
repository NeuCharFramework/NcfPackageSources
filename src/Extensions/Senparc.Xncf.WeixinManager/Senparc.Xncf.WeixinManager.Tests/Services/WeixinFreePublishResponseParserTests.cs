using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinFreePublishResponseParserTests
    {
        [TestMethod]
        public void ParseFreePublishSubmitResponse_AcceptsNumericPublishIdFromFakeWeixinResponse()
        {
            const string response = """{"errcode":0,"errmsg":"ok","publish_id":2247503051}""";

            var result = WeixinOfficialAccountGateway.ParseFreePublishSubmitResponse(response);

            Assert.IsTrue(result.Success);
            Assert.AreEqual("2247503051", result.Value);
            Assert.AreEqual("0", result.ErrorCode);
        }

        [TestMethod]
        public void ParseFreePublishSubmitResponse_AcceptsStringPublishIdFromFakeWeixinResponse()
        {
            const string response = """{"errcode":0,"errmsg":"ok","publish_id":"2247503051"}""";

            var result = WeixinOfficialAccountGateway.ParseFreePublishSubmitResponse(response);

            Assert.IsTrue(result.Success);
            Assert.AreEqual("2247503051", result.Value);
        }

        [TestMethod]
        public void ParseFreePublishSubmitResponse_PreservesLargeNumericPublishId()
        {
            const string response = """{"errcode":0,"publish_id":9223372036854775807}""";

            var result = WeixinOfficialAccountGateway.ParseFreePublishSubmitResponse(response);

            Assert.IsTrue(result.Success);
            Assert.AreEqual("9223372036854775807", result.Value);
        }

        [TestMethod]
        public void ParseFreePublishSubmitResponse_AcceptsStringErrorCodeFromFakeWeixinResponse()
        {
            const string response = """{"errcode":"48001","errmsg":"api unauthorized"}""";

            var result = WeixinOfficialAccountGateway.ParseFreePublishSubmitResponse(response);

            Assert.IsFalse(result.Success);
            Assert.AreEqual("48001", result.ErrorCode);
            Assert.AreEqual("api unauthorized", result.ErrorMessage);
        }

        [TestMethod]
        public void ParseFreePublishSubmitResponse_FailsWhenSuccessfulResponseOmitsPublishId()
        {
            const string response = """{"errcode":0,"errmsg":"ok"}""";

            var result = WeixinOfficialAccountGateway.ParseFreePublishSubmitResponse(response);

            Assert.IsFalse(result.Success);
            Assert.IsTrue(string.IsNullOrWhiteSpace(result.Value));
        }
    }
}
