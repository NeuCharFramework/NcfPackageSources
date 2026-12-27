using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Ncf.Core.Enums;
using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.MP.AdvancedAPIs.Comment.CommentJson;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinCommentServiceTests
    {
        [TestMethod]
        public void ListValidationRejectsSdkBoundaryValues()
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => WeixinCommentService.ValidateList(100, 0, 50, 0));
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => WeixinCommentService.ValidateList(100, 0, 20, 3));
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => WeixinCommentService.ValidateArticle(0));
        }

        [TestMethod]
        public void ReplyValidationTrimsAndBoundsContent()
        {
            Assert.AreEqual("回复", WeixinCommentService.ValidateReply("  回复  "));
            Assert.ThrowsException<ArgumentException>(
                () => WeixinCommentService.ValidateReply(" "));
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => WeixinCommentService.ValidateReply(new string('x', 101)));
        }

        [TestMethod]
        public async Task ListRegistersAccountUsesSdkResultAndAuditsSuccess()
        {
            var account = CreateAccount();
            var accounts = new FakeAccountProvider(account);
            var api = new FakeCommentApi
            {
                ListResult = new ListResultJson
                {
                    errcode = (ReturnCode)0,
                    total = 1,
                    comment = new[]
                    {
                        new ListResultJson_comment
                        {
                            user_comment_id = 7,
                            create_time = 123,
                            content = "hello",
                            comment_type = 1,
                            openid = "openid-1"
                        }
                    }
                }
            };
            var audit = new FakeAuditSink();
            var service = new WeixinCommentService(accounts, api, audit);

            var result = await service.ListAsync(12, 100, null, 0, 20, 0, "admin");

            Assert.IsTrue(result.Success);
            Assert.AreEqual(1, result.Total);
            Assert.AreEqual("hello", result.Comments[0].Content);
            Assert.AreEqual("wx-app", api.LastAppId);
            Assert.IsTrue(accounts.TokenEnsured);
            Assert.IsTrue(audit.Records[0].Success);
            Assert.AreEqual("official-account.comment.list", audit.Records[0].Action);
        }

        [TestMethod]
        public async Task OperationDoesNotReportSuccessForSdkError()
        {
            var api = new FakeCommentApi
            {
                OperationResult = new WxJsonResult
                {
                    errcode = (ReturnCode)48001,
                    errmsg = "api unauthorized"
                }
            };
            var audit = new FakeAuditSink();
            var service = new WeixinCommentService(
                new FakeAccountProvider(CreateAccount()), api, audit);

            var result = await service.DeleteAsync(12, 100, null, 7, "admin");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("48001", result.ErrorCode);
            Assert.AreEqual("api unauthorized", result.ErrorMessage);
            Assert.IsFalse(audit.Records[0].Success);
        }

        private static MpAccount CreateAccount()
        {
            var account = new MpAccount(new MpAccountDto
            {
                Id = 12,
                Name = "Test",
                AppId = "wx-app",
                AppSecret = "secret",
                Token = "token"
            });
            account.Id = 12;
            return account;
        }

        private sealed class FakeAccountProvider : IWeixinCommentAccountProvider
        {
            private readonly MpAccount _account;

            public FakeAccountProvider(MpAccount account)
            {
                _account = account;
            }

            public bool TokenEnsured { get; private set; }

            public Task<MpAccount> GetAsync(int accountId)
                => Task.FromResult(accountId == _account.Id ? _account : null);

            public Task EnsureAccessTokenAsync(MpAccount account)
            {
                TokenEnsured = true;
                return Task.CompletedTask;
            }
        }

        private sealed class FakeCommentApi : IWeixinCommentApiClient
        {
            public string LastAppId { get; private set; }
            public ListResultJson ListResult { get; set; } = new() { errcode = (ReturnCode)0 };
            public WxJsonResult OperationResult { get; set; } = new() { errcode = (ReturnCode)0 };

            public Task<ListResultJson> ListAsync(
                string accessTokenOrAppId, uint msgDataId, uint? index, uint begin,
                uint count, uint type, int timeOut)
            {
                LastAppId = accessTokenOrAppId;
                return Task.FromResult(ListResult);
            }

            public Task<WxJsonResult> OpenAsync(
                string accessTokenOrAppId, uint msgDataId, uint? index, int timeOut)
                => Task.FromResult(OperationResult);

            public Task<WxJsonResult> CloseAsync(
                string accessTokenOrAppId, uint msgDataId, uint? index, int timeOut)
                => Task.FromResult(OperationResult);

            public Task<WxJsonResult> MarkAsync(
                string accessTokenOrAppId, uint msgDataId, uint? index, uint userCommentId, int timeOut)
                => Task.FromResult(OperationResult);

            public Task<WxJsonResult> UnmarkAsync(
                string accessTokenOrAppId, uint msgDataId, uint? index, uint userCommentId, int timeOut)
                => Task.FromResult(OperationResult);

            public Task<WxJsonResult> DeleteAsync(
                string accessTokenOrAppId, uint msgDataId, uint? index, uint userCommentId, int timeOut)
                => Task.FromResult(OperationResult);

            public Task<WxJsonResult> ReplyAsync(
                string accessTokenOrAppId, uint msgDataId, uint? index, uint userCommentId,
                string content, int timeOut)
                => Task.FromResult(OperationResult);

            public Task<WxJsonResult> DeleteReplyAsync(
                string accessTokenOrAppId, uint msgDataId, uint? index, uint userCommentId, int timeOut)
                => Task.FromResult(OperationResult);
        }

        private sealed class FakeAuditSink : IWeixinCommentAuditSink
        {
            public List<AuditRecord> Records { get; } = new();

            public Task RecordAsync(
                int accountId, PlatformType platformType, string operatorName, string action,
                bool success, string detail, string errorCode)
            {
                Records.Add(new AuditRecord(action, success, detail, errorCode));
                return Task.CompletedTask;
            }
        }

        private sealed record AuditRecord(
            string Action, bool Success, string Detail, string ErrorCode);
    }
}
