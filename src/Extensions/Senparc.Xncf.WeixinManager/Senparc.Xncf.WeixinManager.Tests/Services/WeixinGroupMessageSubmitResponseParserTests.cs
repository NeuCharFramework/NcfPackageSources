using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinGroupMessageSubmitResponseParserTests
    {
        [TestMethod]
        public void ParseGroupMessageSubmitResponse_AcceptsNumericMessageIdFromFakeWeixinResponse()
        {
            const string response = """{"errcode":0,"errmsg":"send job submission success","msg_id":34182,"msg_data_id":206227730}""";

            var result = WeixinOfficialAccountGateway.ParseGroupMessageSubmitResponse(response);

            Assert.IsTrue(result.Success);
            Assert.AreEqual("34182", result.Value);
            Assert.AreEqual("0", result.ErrorCode);
        }

        [TestMethod]
        public void ParseGroupMessageSubmitResponse_AcceptsStringMessageIdFromFakeWeixinResponse()
        {
            const string response = """{"errcode":0,"errmsg":"ok","msg_id":"34182"}""";

            var result = WeixinOfficialAccountGateway.ParseGroupMessageSubmitResponse(response);

            Assert.IsTrue(result.Success);
            Assert.AreEqual("34182", result.Value);
        }

        [TestMethod]
        public void ParseGroupMessageSubmitResponse_PreservesLargeNumericMessageId()
        {
            const string response = """{"errcode":0,"msg_id":9223372036854775807}""";

            var result = WeixinOfficialAccountGateway.ParseGroupMessageSubmitResponse(response);

            Assert.IsTrue(result.Success);
            Assert.AreEqual("9223372036854775807", result.Value);
        }

        [TestMethod]
        public void ParseGroupMessageSubmitResponse_AcceptsStringErrorCodeFromFakeWeixinResponse()
        {
            const string response = """{"errcode":"40007","errmsg":"invalid media_id"}""";

            var result = WeixinOfficialAccountGateway.ParseGroupMessageSubmitResponse(response);

            Assert.IsFalse(result.Success);
            Assert.AreEqual("40007", result.ErrorCode);
            Assert.AreEqual("invalid media_id", result.ErrorMessage);
        }

        [TestMethod]
        public void ParseGroupMessageSubmitResponse_FailsWhenSuccessfulResponseOmitsMessageId()
        {
            const string response = """{"errcode":0,"errmsg":"ok"}""";

            var result = WeixinOfficialAccountGateway.ParseGroupMessageSubmitResponse(response);

            Assert.IsFalse(result.Success);
            Assert.IsTrue(string.IsNullOrWhiteSpace(result.Value));
        }

        [TestMethod]
        public void ParseGroupMessageStatusResponse_AcceptsNumericMessageIdFromFakeWeixinResponse()
        {
            const string response = """{"msg_id":34182,"msg_status":"SEND_SUCCESS"}""";

            var result = WeixinOfficialAccountGateway.ParseGroupMessageStatusResponse(response, "34182");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("34182", result.MessageId);
            Assert.AreEqual("SEND_SUCCESS", result.Status);
        }
    }
}
