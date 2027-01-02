using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Ncf.Core.Enums;
using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.MP;
using Senparc.Weixin.MP.AdvancedAPIs.Media;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinMediaInventoryServiceTests
    {
        [TestMethod]
        public async Task CountUsesSdkResponseAndAuditsTheCountOperation()
        {
            var api = new FakeMediaApi
            {
                CountResult = new GetMediaCountResultJson
                {
                    errcode = (ReturnCode)0,
                    image_count = 5,
                    voice_count = 2,
                    video_count = 1,
                    news_count = 3
                }
            };
            var audit = new FakeMediaAuditSink();
            var service = new WeixinMediaInventoryService(
                new FakeMediaAccountProvider(CreateAccount()), api, audit);

            var result = await service.CountAsync(12, "admin");

            Assert.IsTrue(result.Success);
            Assert.AreEqual(5, result.Counts.ImageCount);
            Assert.AreEqual(3, result.Counts.NewsCount);
            Assert.AreEqual("wx-app", api.LastAppId);
            Assert.IsTrue(audit.Records.Single().Success);
            Assert.AreEqual("official-account.media.inventory.count",
                audit.Records.Single().Action);
        }

        [TestMethod]
        public async Task ListUsesAccountTokenBoundaryMapsRemoteItemsAndAuditsSuccess()
        {
            var api = new FakeMediaApi
            {
                CountResult = new GetMediaCountResultJson
                {
                    errcode = (ReturnCode)0,
                    image_count = 3,
                    voice_count = 1,
                    video_count = 2,
                    news_count = 4
                },
                OthersResult = new MediaList_OthersResult
                {
                    errcode = (ReturnCode)0,
                    total_count = 3,
                    item_count = 1,
                    item = new List<MediaList_Others_Item>
                    {
                        new()
                        {
                            media_id = "media-image-1",
                            name = "logo.png",
                            url = "https://example.com/logo.png",
                            update_time = 1766580000
                        }
                    }
                }
            };
            var accounts = new FakeMediaAccountProvider(CreateAccount());
            var audit = new FakeMediaAuditSink();
            var service = new WeixinMediaInventoryService(accounts, api, audit);

            var result = await service.ListAsync(12, " IMAGE ", 2, 20, "admin");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("image", result.MediaType);
            Assert.AreEqual(20, api.LastCount);
            Assert.AreEqual(20, api.LastOffset);
            Assert.AreEqual("wx-app", api.LastAppId);
            Assert.IsTrue(accounts.TokenEnsured);
            Assert.AreEqual("media-image-1", result.Items.Single().MediaId);
            Assert.AreEqual(3, result.Counts.ImageCount);
            Assert.IsTrue(audit.Records.Single().Success);
            Assert.AreEqual("official-account.media.inventory.list", audit.Records.Single().Action);
            Assert.IsFalse(audit.Records.Single().Detail.Contains("access-token"));
        }

        [TestMethod]
        public async Task ListCanSkipCountApiOnLaterPages()
        {
            var api = new FakeMediaApi
            {
                OthersResult = new MediaList_OthersResult
                {
                    errcode = (ReturnCode)0,
                    total_count = 21,
                    item_count = 1,
                    item = new List<MediaList_Others_Item>
                    {
                        new() { media_id = "media-image-21", name = "logo.png" }
                    }
                }
            };
            var service = new WeixinMediaInventoryService(
                new FakeMediaAccountProvider(CreateAccount()), api, new FakeMediaAuditSink());

            var result = await service.ListAsync(12, "image", 2, 20, "admin", includeCounts: false);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(0, api.CountCalls);
            Assert.AreEqual(21, result.Counts.ImageCount);
            Assert.AreEqual(-1, result.Counts.VoiceCount);
        }

        [TestMethod]
        public async Task ListReturnsItemsWhenTheCountEndpointQuotaIsExhausted()
        {
            var api = new FakeMediaApi
            {
                CountResult = new GetMediaCountResultJson
                {
                    errcode = (ReturnCode)45009,
                    errmsg = "reach max api daily quota limit"
                },
                OthersResult = new MediaList_OthersResult
                {
                    errcode = (ReturnCode)0,
                    total_count = 1,
                    item_count = 1,
                    item = new List<MediaList_Others_Item>
                    {
                        new() { media_id = "media-image-1", name = "logo.png" }
                    }
                }
            };
            var audit = new FakeMediaAuditSink();
            var service = new WeixinMediaInventoryService(
                new FakeMediaAccountProvider(CreateAccount()), api, audit);

            var result = await service.ListAsync(12, "image", 1, 20, "admin");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("media-image-1", result.Items.Single().MediaId);
            Assert.AreEqual(1, result.Counts.ImageCount);
            Assert.AreEqual(-1, result.Counts.VoiceCount);
            Assert.IsTrue(audit.Records.Any(z =>
                z.Action == "official-account.media.inventory.count" && !z.Success));
        }

        [TestMethod]
        public async Task DeleteRequiresExplicitConfirmationAndAuditsSdkFailure()
        {
            var api = new FakeMediaApi
            {
                DeleteResult = new WxJsonResult
                {
                    errcode = (ReturnCode)48001,
                    errmsg = "api unauthorized"
                }
            };
            var audit = new FakeMediaAuditSink();
            var service = new WeixinMediaInventoryService(
                new FakeMediaAccountProvider(CreateAccount()), api, audit);

            await Assert.ThrowsExceptionAsync<InvalidOperationException>(
                () => service.DeleteAsync(12, "media-1", false, "admin"));
            Assert.IsNull(api.LastDeletedMediaId);
            Assert.IsFalse(audit.Records.Single().Success);

            audit.Records.Clear();
            var result = await service.DeleteAsync(12, " media-1 ", true, "admin");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("48001", result.ErrorCode);
            Assert.AreEqual("media-1", api.LastDeletedMediaId);
            Assert.IsFalse(audit.Records.Single().Success);
            Assert.AreEqual("official-account.media.delete", audit.Records.Single().Action);
        }

        [TestMethod]
        public void ValidationKeepsSdkPageAndDeleteBoundariesSafe()
        {
            Assert.AreEqual(40, WeixinMediaInventoryService.GetOffset(3, 20));
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => WeixinMediaInventoryService.GetOffset(0, 20));
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => WeixinMediaInventoryService.GetOffset(1, 21));
            Assert.ThrowsException<ArgumentException>(
                () => WeixinMediaInventoryService.NormalizeMediaType("all"));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinMediaInventoryService.ValidateDelete("media-1", false));
            Assert.AreEqual(
                "media-1",
                WeixinMediaInventoryService.ValidateDelete(" media-1 ", true));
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

        private sealed class FakeMediaAccountProvider : IWeixinMediaAccountProvider
        {
            private readonly MpAccount _account;

            public FakeMediaAccountProvider(MpAccount account)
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

        private sealed class FakeMediaApi : IWeixinMediaApiClient
        {
            public string LastAppId { get; private set; }
            public int CountCalls { get; private set; }
            public int LastOffset { get; private set; }
            public int LastCount { get; private set; }
            public string LastDeletedMediaId { get; private set; }
            public GetMediaCountResultJson CountResult { get; set; }
                = new() { errcode = (ReturnCode)0 };
            public MediaList_NewsResult NewsResult { get; set; }
                = new() { errcode = (ReturnCode)0 };
            public MediaList_OthersResult OthersResult { get; set; }
                = new() { errcode = (ReturnCode)0 };
            public WxJsonResult DeleteResult { get; set; }
                = new() { errcode = (ReturnCode)0 };

            public Task<GetMediaCountResultJson> CountAsync(
                string accessTokenOrAppId, int timeOut)
            {
                CountCalls++;
                LastAppId = accessTokenOrAppId;
                return Task.FromResult(CountResult);
            }

            public Task<MediaList_NewsResult> ListNewsAsync(
                string accessTokenOrAppId, int offset, int count, int timeOut)
            {
                LastAppId = accessTokenOrAppId;
                LastOffset = offset;
                LastCount = count;
                return Task.FromResult(NewsResult);
            }

            public Task<MediaList_OthersResult> ListOthersAsync(
                string accessTokenOrAppId,
                UploadMediaFileType mediaType,
                int offset,
                int count,
                int timeOut)
            {
                LastAppId = accessTokenOrAppId;
                LastOffset = offset;
                LastCount = count;
                return Task.FromResult(OthersResult);
            }

            public Task<WxJsonResult> DeleteAsync(
                string accessTokenOrAppId, string mediaId, int timeOut)
            {
                LastAppId = accessTokenOrAppId;
                LastDeletedMediaId = mediaId;
                return Task.FromResult(DeleteResult);
            }

            public Task<WeixinMediaDownloadResult> DownloadAsync(
                string accessTokenOrAppId, string mediaId, int timeOut)
            {
                LastAppId = accessTokenOrAppId;
                return Task.FromResult(new WeixinMediaDownloadResult(
                    true, new byte[] { 0x89, 0x50, 0x4E, 0x47 }, "image/png", null, null));
            }
        }

        private sealed class FakeMediaAuditSink : IWeixinMediaAuditSink
        {
            public List<AuditRecord> Records { get; } = new();

            public Task RecordAsync(
                int accountId,
                PlatformType platformType,
                string operatorName,
                string action,
                bool success,
                string detail,
                string errorCode)
            {
                Records.Add(new AuditRecord(action, success, detail, errorCode));
                return Task.CompletedTask;
            }
        }

        private sealed record AuditRecord(
            string Action, bool Success, string Detail, string ErrorCode);
    }
}
