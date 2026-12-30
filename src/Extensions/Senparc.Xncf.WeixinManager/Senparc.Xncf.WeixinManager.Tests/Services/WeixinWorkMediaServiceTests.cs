using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.Work;
using Senparc.Weixin.Work.AdvancedAPIs.Media;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinWorkMediaServiceTests
    {
        [TestMethod]
        public void BrowserUploadRejectsMismatchesAndEmptyOrOversizedFiles()
        {
            Assert.IsTrue(WeixinWorkMediaService.AcceptsUpload("image", "封面.JPG", 1024));
            Assert.IsTrue(WeixinWorkMediaService.AcceptsUpload("file", "report.pdf", 20 * 1024 * 1024));
            Assert.IsFalse(WeixinWorkMediaService.AcceptsUpload("file", "report.pdf", 20 * 1024 * 1024 + 1));
            Assert.IsFalse(WeixinWorkMediaService.AcceptsUpload("voice", "empty.amr", 0));
            Assert.IsFalse(WeixinWorkMediaService.AcceptsUpload("video", "clip.mp4.exe", 50));
            Assert.IsFalse(WeixinWorkMediaService.AcceptsUpload("image", "report.pdf", 50));
        }

        [TestMethod]
        public async Task ListUsesWorkMediaApiAgentAndAuditsMappedItems()
        {
            var api = new FakeMediaApi
            {
                CountResult = new GetCountResult
                {
                    errcode = (ReturnCode_Work)0,
                    total_count = 3,
                    image_count = 3,
                    voice_count = 1,
                    video_count = 2,
                    file_count = 4,
                    mpnews_count = 5
                },
                ListResult = new BatchGetMaterialResult
                {
                    errcode = (ReturnCode_Work)0,
                    total_count = 3,
                    item_count = 1,
                    itemlist = new List<BatchGetMaterial_Item>
                    {
                        new()
                        {
                            media_id = "work-media-1",
                            filename = "manual.pdf",
                            update_time = 1766580000
                        }
                    }
                }
            };
            var audit = new FakeMediaAuditSink();
            var service = new WeixinWorkMediaService(
                new FakeMediaAccountProvider(CreateAccount()), api, audit);

            var result = await service.ListAsync(12, " FILE ", 2, 20, "admin");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("file", result.MediaType);
            Assert.AreEqual(20, api.LastOffset);
            Assert.AreEqual(20, api.LastCount);
            Assert.AreEqual(100, api.LastAgentId);
            Assert.AreEqual(UploadMediaFileType.file, api.LastMediaType);
            Assert.AreEqual("work-media-1", result.Items.Single().MediaId);
            Assert.AreEqual(5, result.Counts.MpNewsCount);
            Assert.AreEqual("token", api.LastAccessToken);
            Assert.IsTrue(audit.Records.Single().Success);
            Assert.AreEqual("work-weixin.media.inventory.list",
                audit.Records.Single().Action);
            Assert.IsFalse(audit.Records.Single().Detail.Contains("token"));
        }

        [TestMethod]
        public async Task UploadUsesPermanentWorkMediaApiAndDoesNotAuditTheFilePath()
        {
            var api = new FakeMediaApi
            {
                UploadResult = new UploadForeverResultJson
                {
                    errcode = (ReturnCode_Work)0,
                    media_id = "uploaded-media"
                }
            };
            var audit = new FakeMediaAuditSink();
            var service = new WeixinWorkMediaService(
                new FakeMediaAccountProvider(CreateAccount()), api, audit);

            var sourcePath = typeof(WeixinWorkMediaServiceTests).Assembly.Location;
            var result = await service.UploadAsync(
                12, "image", sourcePath, "admin");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("uploaded-media", result.MediaId);
            Assert.AreEqual(UploadMediaFileType.image, api.LastMediaType);
            Assert.AreEqual(100, api.LastAgentId);
            Assert.AreEqual(Path.GetFullPath(sourcePath), api.LastMediaPath);
            Assert.IsTrue(audit.Records.Single().Success);
            Assert.IsFalse(audit.Records.Single().Detail.Contains(sourcePath));
            Assert.AreEqual("work-weixin.media.upload", audit.Records.Single().Action);
        }

        [TestMethod]
        public async Task DeleteRequiresConfirmationAndAuditsSdkFailure()
        {
            var api = new FakeMediaApi
            {
                DeleteResult = new WorkJsonResult
                {
                    errcode = (ReturnCode_Work)48001,
                    errmsg = "api unauthorized"
                }
            };
            var audit = new FakeMediaAuditSink();
            var service = new WeixinWorkMediaService(
                new FakeMediaAccountProvider(CreateAccount()), api, audit);

            await Assert.ThrowsExceptionAsync<InvalidOperationException>(
                () => service.DeleteAsync(12, "work-media-1", false, "admin"));
            Assert.IsNull(api.LastDeletedMediaId);
            Assert.IsFalse(audit.Records.Single().Success);

            audit.Records.Clear();
            var result = await service.DeleteAsync(
                12, " work-media-1 ", true, "admin");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("48001", result.ErrorCode);
            Assert.AreEqual("work-media-1", api.LastDeletedMediaId);
            Assert.AreEqual(100, api.LastAgentId);
            Assert.IsFalse(audit.Records.Single().Success);
            Assert.AreEqual("work-weixin.media.delete", audit.Records.Single().Action);
        }

        [TestMethod]
        public void ValidationKeepsWorkMediaApiBoundariesSafe()
        {
            Assert.AreEqual(40, WeixinWorkMediaService.GetOffset(3, 20));
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => WeixinWorkMediaService.GetOffset(0, 20));
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => WeixinWorkMediaService.GetOffset(1, 101));
            Assert.ThrowsException<ArgumentException>(
                () => WeixinWorkMediaService.NormalizeMediaType("mpnews"));
            Assert.ThrowsException<FileNotFoundException>(
                () => WeixinWorkMediaService.ValidateUploadPath(
                    "ncf-work-media-does-not-exist"));
            Assert.ThrowsException<InvalidOperationException>(
                () => WeixinWorkMediaService.ValidateDelete("media-1", false));
            Assert.AreEqual(
                "media-1",
                WeixinWorkMediaService.ValidateDelete(" media-1 ", true));
        }

        private static WeixinWorkMediaAccount CreateAccount()
            => new(12, "Test", true, "corp-id", "100");

        private sealed class FakeMediaAccountProvider : IWeixinWorkMediaAccountProvider
        {
            private readonly WeixinWorkMediaAccount _account;

            public FakeMediaAccountProvider(WeixinWorkMediaAccount account)
            {
                _account = account;
            }

            public Task<WeixinWorkMediaAccount> GetAsync(int accountId)
                => Task.FromResult(accountId == _account.Id ? _account : null);

            public Task<string> GetAccessTokenAsync(int accountId)
                => Task.FromResult(accountId == _account.Id ? "token" : null);
        }

        private sealed class FakeMediaApi : IWeixinWorkMediaApiClient
        {
            public string LastAccessToken { get; private set; }
            public int LastAgentId { get; private set; }
            public UploadMediaFileType LastMediaType { get; private set; }
            public int LastOffset { get; private set; }
            public int LastCount { get; private set; }
            public string LastMediaPath { get; private set; }
            public string LastDeletedMediaId { get; private set; }
            public GetCountResult CountResult { get; set; }
                = new() { errcode = (ReturnCode_Work)0 };
            public BatchGetMaterialResult ListResult { get; set; }
                = new() { errcode = (ReturnCode_Work)0 };
            public UploadForeverResultJson UploadResult { get; set; }
                = new() { errcode = (ReturnCode_Work)0 };
            public WorkJsonResult DeleteResult { get; set; }
                = new() { errcode = (ReturnCode_Work)0 };

            public Task<GetCountResult> CountAsync(
                string accessTokenOrAppKey, int agentId)
            {
                LastAccessToken = accessTokenOrAppKey;
                LastAgentId = agentId;
                return Task.FromResult(CountResult);
            }

            public Task<BatchGetMaterialResult> ListAsync(
                string accessTokenOrAppKey,
                UploadMediaFileType mediaType,
                int agentId,
                int offset,
                int count,
                int timeOut)
            {
                LastAccessToken = accessTokenOrAppKey;
                LastMediaType = mediaType;
                LastAgentId = agentId;
                LastOffset = offset;
                LastCount = count;
                return Task.FromResult(ListResult);
            }

            public Task<UploadForeverResultJson> UploadAsync(
                string accessTokenOrAppKey,
                UploadMediaFileType mediaType,
                int agentId,
                string media,
                int timeOut)
            {
                LastAccessToken = accessTokenOrAppKey;
                LastMediaType = mediaType;
                LastAgentId = agentId;
                LastMediaPath = media;
                return Task.FromResult(UploadResult);
            }

            public Task<WorkJsonResult> DeleteAsync(
                string accessTokenOrAppKey,
                int agentId,
                string mediaId)
            {
                LastAccessToken = accessTokenOrAppKey;
                LastAgentId = agentId;
                LastDeletedMediaId = mediaId;
                return Task.FromResult(DeleteResult);
            }
        }

        private sealed class FakeMediaAuditSink : IWeixinWorkMediaAuditSink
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
