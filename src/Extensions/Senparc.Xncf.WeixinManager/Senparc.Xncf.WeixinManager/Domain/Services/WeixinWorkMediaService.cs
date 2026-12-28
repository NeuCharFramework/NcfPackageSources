/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinWorkMediaService.cs
    File description: Audited WeCom permanent media inventory workflow.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.Work;
using Senparc.Weixin.Work.AdvancedAPIs;
using Senparc.Weixin.Work.AdvancedAPIs.Media;
using Senparc.Weixin.Work.Containers;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>Provides a Work account and obtains its access token without exposing credentials.</summary>
    public interface IWeixinWorkMediaAccountProvider
    {
        Task<WeixinWorkMediaAccount> GetAsync(int accountId);

        Task<string> GetAccessTokenAsync(int accountId);
    }

    /// <summary>Adapts the protected platform-account credentials to the Work media workflow.</summary>
    public sealed class WeixinWorkMediaAccountProvider : IWeixinWorkMediaAccountProvider
    {
        private readonly WeixinPlatformAccountService _accounts;

        public WeixinWorkMediaAccountProvider(WeixinPlatformAccountService accounts)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
        }

        public async Task<WeixinWorkMediaAccount> GetAsync(int accountId)
        {
            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.Work)
                .ConfigureAwait(false);
            return account == null
                ? null
                : new WeixinWorkMediaAccount(
                    account.Id,
                    account.Name,
                    account.Enabled,
                    account.WeixinCorpId,
                    account.WeixinCorpAgentId);
        }

        public async Task<string> GetAccessTokenAsync(int accountId)
        {
            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.Work)
                .ConfigureAwait(false);
            if (account == null || !account.Enabled)
            {
                throw new InvalidOperationException("企业微信配置不存在或已停用。");
            }

            var secret = _accounts.Unprotect(account.WeixinCorpSecretProtected);
            if (string.IsNullOrWhiteSpace(account.WeixinCorpId)
                || string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException(
                    "企业微信配置不完整，请配置 CorpId 和企业微信 Secret。");
            }

            await AccessTokenContainer.RegisterAsync(account.WeixinCorpId, secret)
                .ConfigureAwait(false);
            var tokenResult = await AccessTokenContainer.GetTokenResultAsync(
                account.WeixinCorpId, secret, true).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(tokenResult?.access_token))
            {
                throw new InvalidOperationException("企业微信未返回 AccessToken。");
            }

            return tokenResult.access_token;
        }
    }

    /// <summary>Defines the Work MediaApi calls used by the inventory workflow.</summary>
    public interface IWeixinWorkMediaApiClient
    {
        Task<GetCountResult> CountAsync(string accessTokenOrAppKey, int agentId);

        Task<BatchGetMaterialResult> ListAsync(
            string accessTokenOrAppKey,
            UploadMediaFileType mediaType,
            int agentId,
            int offset,
            int count,
            int timeOut);

        Task<UploadForeverResultJson> UploadAsync(
            string accessTokenOrAppKey,
            UploadMediaFileType mediaType,
            int agentId,
            string media,
            int timeOut);

        Task<WorkJsonResult> DeleteAsync(
            string accessTokenOrAppKey,
            int agentId,
            string mediaId);
    }

    /// <summary>Calls the installed Senparc.Weixin.Work permanent-media APIs.</summary>
    public sealed class SenparcWeixinWorkMediaApiClient : IWeixinWorkMediaApiClient
    {
        public Task<GetCountResult> CountAsync(
            string accessTokenOrAppKey, int agentId)
            => MediaApi.GetCountAsync(accessTokenOrAppKey, agentId);

        public Task<BatchGetMaterialResult> ListAsync(
            string accessTokenOrAppKey,
            UploadMediaFileType mediaType,
            int agentId,
            int offset,
            int count,
            int timeOut)
            => MediaApi.BatchGetMaterialAsync(
                accessTokenOrAppKey, mediaType, agentId, offset, count, timeOut);

        public Task<UploadForeverResultJson> UploadAsync(
            string accessTokenOrAppKey,
            UploadMediaFileType mediaType,
            int agentId,
            string media,
            int timeOut)
            => MediaApi.AddMaterialAsync(
                accessTokenOrAppKey, mediaType, agentId, media, timeOut);

        public Task<WorkJsonResult> DeleteAsync(
            string accessTokenOrAppKey,
            int agentId,
            string mediaId)
            => MediaApi.DeleteForeverMaterialAsync(
                accessTokenOrAppKey, agentId, mediaId);
    }

    /// <summary>Allows Work media operations to persist account-scoped audit records.</summary>
    public interface IWeixinWorkMediaAuditSink
    {
        Task RecordAsync(
            int accountId,
            PlatformType platformType,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode);
    }

    /// <summary>Persists Work media audit records in the shared audit table.</summary>
    public sealed class WeixinWorkMediaAuditLogSink : IWeixinWorkMediaAuditSink
    {
        private readonly WeixinAuditLogService _audit;

        public WeixinWorkMediaAuditLogSink(WeixinAuditLogService audit)
        {
            _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        }

        public Task RecordAsync(
            int accountId,
            PlatformType platformType,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode)
            => _audit.RecordAsync(
                accountId, platformType, operatorName, action, success, detail, errorCode);
    }

    public sealed record WeixinWorkMediaAccount(
        int Id,
        string Name,
        bool Enabled,
        string CorpId,
        string AgentId);

    public sealed record WeixinWorkMediaCounts(
        int ImageCount,
        int VoiceCount,
        int VideoCount,
        int FileCount,
        int MpNewsCount,
        int TotalCount);

    public sealed record WeixinWorkMediaItem(
        string MediaId,
        string MediaType,
        string Name,
        long UpdateTime);

    public sealed record WeixinWorkMediaCountResult(
        bool Success,
        WeixinWorkMediaCounts Counts,
        string ErrorCode,
        string ErrorMessage);

    public sealed record WeixinWorkMediaInventoryResult(
        bool Success,
        string MediaType,
        int Page,
        int PageSize,
        int TotalCount,
        int ItemCount,
        bool HasMore,
        WeixinWorkMediaCounts Counts,
        IReadOnlyList<WeixinWorkMediaItem> Items,
        string ErrorCode,
        string ErrorMessage);

    public sealed record WeixinWorkMediaUploadResult(
        bool Success,
        string MediaType,
        string MediaId,
        string ErrorCode,
        string ErrorMessage);

    public sealed record WeixinWorkMediaOperationResult(
        bool Success,
        string MediaId,
        string ErrorCode,
        string ErrorMessage);

    /// <summary>
    /// Lists, uploads, and deletes permanent media using SDK-compatible temporary files.
    /// </summary>
    public sealed class WeixinWorkMediaService
    {
        public const int DefaultTimeout = 120000;
        public const int MaximumPageSize = 100;

        private readonly IWeixinWorkMediaAccountProvider _accounts;
        private readonly IWeixinWorkMediaApiClient _api;
        private readonly IWeixinWorkMediaAuditSink _audit;

        public WeixinWorkMediaService(
            IWeixinWorkMediaAccountProvider accounts,
            IWeixinWorkMediaApiClient api,
            IWeixinWorkMediaAuditSink audit)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _api = api ?? throw new ArgumentNullException(nameof(api));
            _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        }

        public async Task<WeixinWorkMediaCountResult> CountAsync(
            int accountId, string operatorName)
        {
            const string action = "work-weixin.media.inventory.count";
            var account = await GetOperationalAccountAsync(
                accountId, operatorName, action).ConfigureAwait(false);
            try
            {
                var result = ToCountResult(
                    await _api.CountAsync(
                        await GetAccessTokenAsync(account).ConfigureAwait(false),
                        GetAgentId(account)).ConfigureAwait(false));
                await RecordAsync(
                    account,
                    operatorName,
                    action,
                    result.Success,
                    "media inventory count",
                    result.ErrorCode).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinWorkMediaInventoryResult> ListAsync(
            int accountId,
            string mediaType,
            int page,
            int pageSize,
            string operatorName)
        {
            const string action = "work-weixin.media.inventory.list";
            string normalizedType;
            int offset;
            try
            {
                normalizedType = NormalizeMediaType(mediaType);
                offset = GetOffset(page, pageSize);
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }

            var account = await GetOperationalAccountAsync(
                accountId, operatorName, action).ConfigureAwait(false);
            try
            {
                var accessToken = await GetAccessTokenAsync(account).ConfigureAwait(false);
                var counts = ToCountResult(
                    await _api.CountAsync(
                        accessToken, GetAgentId(account)).ConfigureAwait(false));
                if (!counts.Success)
                {
                    var countFailure = FailureInventory(
                        normalizedType, page, pageSize, counts.Counts,
                        counts.ErrorCode, counts.ErrorMessage);
                    await RecordAsync(
                        account,
                        operatorName,
                        action,
                        false,
                        $"type:{normalizedType};page:{page};page_size:{pageSize}",
                        counts.ErrorCode).ConfigureAwait(false);
                    return countFailure;
                }

                var response = await _api.ListAsync(
                    accessToken,
                    ParseMediaType(normalizedType),
                    GetAgentId(account),
                    offset,
                    pageSize,
                    DefaultTimeout).ConfigureAwait(false);
                var result = ToInventoryResult(
                    response, normalizedType, page, pageSize, counts.Counts);
                await RecordAsync(
                    account,
                    operatorName,
                    action,
                    result.Success,
                    $"type:{normalizedType};page:{page};page_size:{pageSize};total:{result.TotalCount}",
                    result.ErrorCode).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinWorkMediaUploadResult> UploadAsync(
            int accountId,
            string mediaType,
            string mediaPath,
            string operatorName)
        {
            const string action = "work-weixin.media.upload";
            string normalizedType;
            string normalizedPath;
            try
            {
                normalizedType = NormalizeMediaType(mediaType);
                normalizedPath = ValidateUploadPath(mediaPath);
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }

            var account = await GetOperationalAccountAsync(
                accountId, operatorName, action).ConfigureAwait(false);
            try
            {
                var response = await _api.UploadAsync(
                    await GetAccessTokenAsync(account).ConfigureAwait(false),
                    ParseMediaType(normalizedType),
                    GetAgentId(account),
                    normalizedPath,
                    DefaultTimeout).ConfigureAwait(false);
                var result = ToUploadResult(response, normalizedType);
                await RecordAsync(
                    account,
                    operatorName,
                    action,
                    result.Success,
                    $"type:{normalizedType}",
                    result.ErrorCode).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinWorkMediaOperationResult> DeleteAsync(
            int accountId,
            string mediaId,
            bool confirmed,
            string operatorName)
        {
            const string action = "work-weixin.media.delete";
            string normalizedMediaId;
            try
            {
                normalizedMediaId = ValidateDelete(mediaId, confirmed);
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }

            var account = await GetOperationalAccountAsync(
                accountId, operatorName, action).ConfigureAwait(false);
            try
            {
                var response = await _api.DeleteAsync(
                    await GetAccessTokenAsync(account).ConfigureAwait(false),
                    GetAgentId(account),
                    normalizedMediaId).ConfigureAwait(false);
                var result = ToOperationResult(response, normalizedMediaId);
                await RecordAsync(
                    account,
                    operatorName,
                    action,
                    result.Success,
                    $"media_id:{normalizedMediaId}",
                    result.ErrorCode).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        public static string NormalizeMediaType(string mediaType)
        {
            mediaType = mediaType?.Trim().ToLowerInvariant();
            if (mediaType is not ("image" or "voice" or "video" or "file"))
            {
                throw new ArgumentException(
                    "企业微信素材类型只能是 image、voice、video 或 file。",
                    nameof(mediaType));
            }

            return mediaType;
        }

        public static UploadMediaFileType ParseMediaType(string mediaType)
            => Enum.Parse<UploadMediaFileType>(
                NormalizeMediaType(mediaType), ignoreCase: true);

        public static int GetOffset(int page, int pageSize)
        {
            if (page < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(page), "页码必须从 1 开始。");
            }
            if (pageSize < 1 || pageSize > MaximumPageSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(pageSize),
                    $"每页数量必须在 1 到 {MaximumPageSize} 之间。");
            }

            var offset = ((long)page - 1) * pageSize;
            if (offset > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(page), "页码超出企业微信接口支持范围。");
            }

            return (int)offset;
        }

        public static bool AcceptsUpload(string type, string fileName, long length)
        {
            if (length <= 0 || length > 20 * 1024 * 1024 || string.IsNullOrWhiteSpace(fileName)) return false;
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            return type switch
            {
                "image" => extension is ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp",
                "voice" => extension is ".amr" or ".mp3",
                "video" => extension == ".mp4",
                "file" => extension is ".pdf" or ".txt" or ".csv" or ".doc" or ".docx" or ".xls" or ".xlsx" or ".ppt" or ".pptx" or ".zip",
                _ => false
            };
        }

        public static string ValidateUploadPath(string mediaPath)
        {
            mediaPath = mediaPath?.Trim();
            if (string.IsNullOrWhiteSpace(mediaPath))
            {
                throw new ArgumentException(
                    "上传文件的服务器本地路径不能为空。", nameof(mediaPath));
            }

            var fullPath = Path.GetFullPath(mediaPath);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException(
                    "上传文件在服务器上不存在。", fullPath);
            }

            return fullPath;
        }

        public static string ValidateDelete(string mediaId, bool confirmed)
        {
            if (!confirmed)
            {
                throw new InvalidOperationException(
                    "删除企业微信永久素材必须明确确认。");
            }

            mediaId = mediaId?.Trim();
            if (string.IsNullOrWhiteSpace(mediaId))
            {
                throw new ArgumentException(
                    "企业微信素材 media_id 不能为空。", nameof(mediaId));
            }
            if (mediaId.Length > 512)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(mediaId), "企业微信素材 media_id 不能超过 512 个字符。");
            }

            return mediaId;
        }

        public static WeixinWorkMediaCountResult ToCountResult(
            GetCountResult response)
        {
            if (response == null)
            {
                return new WeixinWorkMediaCountResult(
                    false,
                    EmptyCounts,
                    "MEDIA_API_EMPTY_RESPONSE",
                    "企业微信素材数量接口未返回结果。");
            }

            var counts = new WeixinWorkMediaCounts(
                Math.Max(0, response.image_count),
                Math.Max(0, response.voice_count),
                Math.Max(0, response.video_count),
                Math.Max(0, response.file_count),
                Math.Max(0, response.mpnews_count),
                Math.Max(0, response.total_count));
            var success = response.ErrorCodeValue == 0;
            return new WeixinWorkMediaCountResult(
                success,
                counts,
                success ? null : response.ErrorCodeValue.ToString(),
                success ? null : response.errmsg ?? "企业微信素材数量读取失败。");
        }

        public static WeixinWorkMediaInventoryResult ToInventoryResult(
            BatchGetMaterialResult response,
            string mediaType,
            int page,
            int pageSize,
            WeixinWorkMediaCounts counts)
        {
            mediaType = NormalizeMediaType(mediaType);
            if (response == null)
            {
                return FailureInventory(
                    mediaType,
                    page,
                    pageSize,
                    counts,
                    "MEDIA_API_EMPTY_RESPONSE",
                    "企业微信素材列表接口未返回结果。");
            }
            if (response.ErrorCodeValue != 0)
            {
                return FailureInventory(
                    mediaType,
                    page,
                    pageSize,
                    counts,
                    response.ErrorCodeValue.ToString(),
                    response.errmsg ?? "企业微信素材列表读取失败。");
            }

            var items = (response.itemlist ?? new List<BatchGetMaterial_Item>())
                .Select(item => new WeixinWorkMediaItem(
                    item.media_id,
                    mediaType,
                    string.IsNullOrWhiteSpace(item.filename)
                        ? item.media_id
                        : item.filename,
                    item.update_time))
                .ToList();
            return new WeixinWorkMediaInventoryResult(
                true,
                mediaType,
                page,
                pageSize,
                Math.Max(0, response.total_count),
                Math.Max(0, response.item_count),
                (long)page * pageSize < Math.Max(0, response.total_count),
                counts,
                items,
                null,
                null);
        }

        public static WeixinWorkMediaUploadResult ToUploadResult(
            UploadForeverResultJson response, string mediaType)
        {
            mediaType = NormalizeMediaType(mediaType);
            if (response == null)
            {
                return new WeixinWorkMediaUploadResult(
                    false,
                    mediaType,
                    null,
                    "MEDIA_API_EMPTY_RESPONSE",
                    "企业微信素材上传接口未返回结果。");
            }

            var success = response.ErrorCodeValue == 0
                && !string.IsNullOrWhiteSpace(response.media_id);
            return new WeixinWorkMediaUploadResult(
                success,
                mediaType,
                response.media_id,
                success
                    ? null
                    : response.ErrorCodeValue == 0
                        ? "MEDIA_API_EMPTY_MEDIA_ID"
                        : response.ErrorCodeValue.ToString(),
                success
                    ? null
                    : response.ErrorCodeValue == 0
                        ? "企业微信素材上传未返回 media_id。"
                        : response.errmsg ?? "企业微信素材上传失败。");
        }

        public static WeixinWorkMediaOperationResult ToOperationResult(
            WorkJsonResult response, string mediaId)
        {
            if (response == null)
            {
                return new WeixinWorkMediaOperationResult(
                    false,
                    mediaId,
                    "MEDIA_API_EMPTY_RESPONSE",
                    "企业微信素材删除接口未返回结果。");
            }

            var success = response.ErrorCodeValue == 0;
            return new WeixinWorkMediaOperationResult(
                success,
                mediaId,
                success ? null : response.ErrorCodeValue.ToString(),
                success ? null : response.errmsg ?? "企业微信永久素材删除失败。");
        }

        private static WeixinWorkMediaInventoryResult FailureInventory(
            string mediaType,
            int page,
            int pageSize,
            WeixinWorkMediaCounts counts,
            string errorCode,
            string errorMessage)
            => new(
                false,
                mediaType,
                page,
                pageSize,
                0,
                0,
                false,
                counts ?? EmptyCounts,
                Array.Empty<WeixinWorkMediaItem>(),
                errorCode,
                errorMessage);

        private async Task<WeixinWorkMediaAccount> GetOperationalAccountAsync(
            int accountId, string operatorName, string action)
        {
            try
            {
                if (accountId <= 0)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(accountId), "企业微信配置必须有效。");
                }

                var account = await _accounts.GetAsync(accountId).ConfigureAwait(false);
                if (account == null)
                {
                    throw new InvalidOperationException("企业微信配置不存在。");
                }
                if (!account.Enabled)
                {
                    throw new InvalidOperationException("企业微信配置已停用。");
                }
                if (string.IsNullOrWhiteSpace(account.CorpId))
                {
                    throw new InvalidOperationException("企业微信 CorpId 未配置。");
                }

                _ = GetAgentId(account);
                return account;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        private async Task<string> GetAccessTokenAsync(WeixinWorkMediaAccount account)
        {
            var token = await _accounts.GetAccessTokenAsync(account.Id)
                .ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new InvalidOperationException(
                    "企业微信未返回可用的 AccessToken。");
            }

            return token;
        }

        private static int GetAgentId(WeixinWorkMediaAccount account)
        {
            if (!int.TryParse(account.AgentId, out var agentId) || agentId <= 0)
            {
                throw new InvalidOperationException(
                    "企业微信配置中的应用 AgentId 必须是正整数。");
            }

            return agentId;
        }

        private Task RecordAsync(
            WeixinWorkMediaAccount account,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode)
            => _audit.RecordAsync(
                account.Id,
                PlatformType.Work,
                operatorName,
                action,
                success,
                detail,
                errorCode);

        private Task RecordFailureAsync(
            int accountId,
            string operatorName,
            string action,
            Exception exception)
            => _audit.RecordAsync(
                accountId,
                PlatformType.Work,
                operatorName,
                action,
                false,
                $"failure:{exception.GetType().Name}",
                exception.GetType().Name);

        private static readonly WeixinWorkMediaCounts EmptyCounts = new(0, 0, 0, 0, 0, 0);
    }
}
