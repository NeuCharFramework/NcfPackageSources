/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinMediaInventoryService.cs
    File description: Official-account permanent media inventory workflow.

    Created by: Senparc - 20261227

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Enums;
using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.MP;
using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Weixin.MP.AdvancedAPIs.Media;
using Senparc.Weixin.MP.Containers;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>Provides the configured official account and its SDK access token.</summary>
    public interface IWeixinMediaAccountProvider
    {
        Task<MpAccount> GetAsync(int accountId);

        Task EnsureAccessTokenAsync(MpAccount account);
    }

    /// <summary>Adapts protected MP credentials to the media inventory workflow.</summary>
    public sealed class MpAccountMediaAccountProvider : IWeixinMediaAccountProvider
    {
        private readonly MpAccountService _accounts;

        public MpAccountMediaAccountProvider(MpAccountService accounts)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
        }

        public Task<MpAccount> GetAsync(int accountId)
            => _accounts.GetObjectAsync(z => z.Id == accountId);

        public async Task EnsureAccessTokenAsync(MpAccount account)
        {
            if (account == null)
            {
                throw new InvalidOperationException("公众号配置不存在。");
            }

            if (!await AccessTokenContainer.CheckRegisteredAsync(account.AppId).ConfigureAwait(false))
            {
                await _accounts.RegisterAccessTokenAsync(account).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Defines the permanent-media APIs available in the installed MP SDK.</summary>
    public interface IWeixinMediaApiClient
    {
        Task<GetMediaCountResultJson> CountAsync(string accessTokenOrAppId, int timeOut);

        Task<MediaList_NewsResult> ListNewsAsync(
            string accessTokenOrAppId, int offset, int count, int timeOut);

        Task<MediaList_OthersResult> ListOthersAsync(
            string accessTokenOrAppId, UploadMediaFileType mediaType,
            int offset, int count, int timeOut);

        Task<WxJsonResult> DeleteAsync(
            string accessTokenOrAppId, string mediaId, int timeOut);

        Task<WeixinMediaDownloadResult> DownloadAsync(
            string accessTokenOrAppId, string mediaId, int timeOut);
    }

    public sealed record WeixinMediaDownloadResult(
        bool Success,
        byte[] Content,
        string ContentType,
        string ErrorCode,
        string ErrorMessage);

    /// <summary>Calls only the permanent-media APIs supplied by Senparc.Weixin.MP.</summary>
    public sealed class SenparcWeixinMediaApiClient : IWeixinMediaApiClient
    {
        public Task<GetMediaCountResultJson> CountAsync(
            string accessTokenOrAppId, int timeOut)
            => MediaApi.GetMediaCountAsync(accessTokenOrAppId);

        public Task<MediaList_NewsResult> ListNewsAsync(
            string accessTokenOrAppId, int offset, int count, int timeOut)
            => MediaApi.GetNewsMediaListAsync(
                accessTokenOrAppId, offset, count, timeOut);

        public Task<MediaList_OthersResult> ListOthersAsync(
            string accessTokenOrAppId,
            UploadMediaFileType mediaType,
            int offset,
            int count,
            int timeOut)
            => MediaApi.GetOthersMediaListAsync(
                accessTokenOrAppId, mediaType, offset, count, timeOut);

        public Task<WxJsonResult> DeleteAsync(
            string accessTokenOrAppId, string mediaId, int timeOut)
            => MediaApi.DeleteForeverMediaAsync(
                accessTokenOrAppId, mediaId, timeOut);

        public async Task<WeixinMediaDownloadResult> DownloadAsync(
            string accessTokenOrAppId, string mediaId, int timeOut)
        {
            await using var stream = new System.IO.MemoryStream();
            await MediaApi.GetForeverMediaAsync(
                accessTokenOrAppId, mediaId, stream, timeOut).ConfigureAwait(false);
            var content = stream.ToArray();
            if (content.Length == 0)
            {
                return new WeixinMediaDownloadResult(
                    false, Array.Empty<byte>(), null, "MEDIA_API_EMPTY_RESPONSE",
                    "微信永久素材下载未返回内容。");
            }

            if (content[0] == (byte)'{')
            {
                var json = System.Text.Encoding.UTF8.GetString(content);
                try
                {
                    using var document = System.Text.Json.JsonDocument.Parse(json);
                    var root = document.RootElement;
                    var errorCode = root.TryGetProperty("errcode", out var errcode)
                        ? errcode.ToString()
                        : "MEDIA_API_JSON_RESPONSE";
                    var errorMessage = root.TryGetProperty("errmsg", out var errmsg)
                        ? errmsg.GetString()
                        : "微信永久素材下载返回了错误信息。";
                    return new WeixinMediaDownloadResult(
                        false, Array.Empty<byte>(), null, errorCode, errorMessage);
                }
                catch (System.Text.Json.JsonException)
                {
                    return new WeixinMediaDownloadResult(
                        false, Array.Empty<byte>(), null, "MEDIA_API_JSON_RESPONSE",
                        "微信永久素材下载返回了无法识别的结果。");
                }
            }

            return new WeixinMediaDownloadResult(
                true,
                content,
                WeixinOfficialMediaStore.DetectContentType(content),
                null,
                null);
        }
    }

    /// <summary>Allows inventory operations to persist account-scoped audit records.</summary>
    public interface IWeixinMediaAuditSink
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

    /// <summary>Persists media inventory audit records in the shared audit table.</summary>
    public sealed class WeixinMediaAuditLogSink : IWeixinMediaAuditSink
    {
        private readonly WeixinAuditLogService _audit;

        public WeixinMediaAuditLogSink(WeixinAuditLogService audit)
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

    public sealed record WeixinMediaCounts(
        int ImageCount,
        int VoiceCount,
        int VideoCount,
        int ThumbCount,
        int NewsCount);

    public sealed record WeixinMediaItem(
        string MediaId,
        string MediaType,
        string Name,
        string Url,
        long UpdateTime);

    public sealed record WeixinMediaCountResult(
        bool Success,
        WeixinMediaCounts Counts,
        string ErrorCode,
        string ErrorMessage);

    public sealed record WeixinMediaInventoryResult(
        bool Success,
        string MediaType,
        int Page,
        int PageSize,
        int TotalCount,
        int ItemCount,
        bool HasMore,
        WeixinMediaCounts Counts,
        IReadOnlyList<WeixinMediaItem> Items,
        string ErrorCode,
        string ErrorMessage);

    public sealed record WeixinMediaOperationResult(
        bool Success,
        string MediaId,
        string ErrorCode,
        string ErrorMessage);

    /// <summary>
    /// Lists, counts, and safely deletes permanent official-account media.
    /// It never stores or returns an access token.
    /// </summary>
    public sealed class WeixinMediaInventoryService
    {
        public const int DefaultTimeout = 120000;
        public const int MaximumPageSize = 20;

        private readonly IWeixinMediaAccountProvider _accounts;
        private readonly IWeixinMediaApiClient _api;
        private readonly IWeixinMediaAuditSink _audit;

        public WeixinMediaInventoryService(
            IWeixinMediaAccountProvider accounts,
            IWeixinMediaApiClient api,
            IWeixinMediaAuditSink audit)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _api = api ?? throw new ArgumentNullException(nameof(api));
            _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        }

        public async Task<WeixinMediaCountResult> CountAsync(
            int accountId, string operatorName)
        {
            const string action = "official-account.media.inventory.count";
            var account = await GetOperationalAccountAsync(
                accountId, operatorName, action).ConfigureAwait(false);
            try
            {
                var result = ToCountResult(
                    await _api.CountAsync(account.AppId, DefaultTimeout).ConfigureAwait(false));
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

        public async Task<WeixinMediaInventoryResult> ListAsync(
            int accountId,
            string mediaType,
            int page,
            int pageSize,
            string operatorName,
            bool includeCounts = true)
        {
            const string action = "official-account.media.inventory.list";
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
                var counts = UnknownCounts;
                if (includeCounts)
                {
                    var countResult = ToCountResult(
                        await _api.CountAsync(account.AppId, DefaultTimeout).ConfigureAwait(false));
                    if (countResult.Success)
                    {
                        counts = countResult.Counts;
                    }
                    else
                    {
                        await RecordAsync(
                            account,
                            operatorName,
                            "official-account.media.inventory.count",
                            false,
                            $"type:{normalizedType};page:{page};page_size:{pageSize}",
                            countResult.ErrorCode).ConfigureAwait(false);
                    }
                }

                var listResult = normalizedType == "news"
                    ? ToNewsInventoryResult(
                        await _api.ListNewsAsync(
                            account.AppId, offset, pageSize, DefaultTimeout)
                            .ConfigureAwait(false),
                        normalizedType,
                        page,
                        pageSize,
                        counts)
                    : ToOthersInventoryResult(
                        await _api.ListOthersAsync(
                            account.AppId,
                            ParseMediaType(normalizedType),
                            offset,
                            pageSize,
                            DefaultTimeout).ConfigureAwait(false),
                        normalizedType,
                        page,
                        pageSize,
                        counts);

                await RecordAsync(
                    account,
                    operatorName,
                    action,
                    listResult.Success,
                    $"type:{normalizedType};page:{page};page_size:{pageSize};total:{listResult.TotalCount}",
                    listResult.ErrorCode).ConfigureAwait(false);
                return listResult;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinMediaOperationResult> DeleteAsync(
            int accountId,
            string mediaId,
            bool confirmed,
            string operatorName)
        {
            const string action = "official-account.media.delete";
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
                var result = ToOperationResult(
                    await _api.DeleteAsync(
                        account.AppId, normalizedMediaId, DefaultTimeout)
                        .ConfigureAwait(false),
                    normalizedMediaId);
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
            if (mediaType is not ("image" or "voice" or "video" or "thumb" or "news"))
            {
                throw new ArgumentException(
                    "素材类型只能是 image、voice、video、thumb 或 news。", nameof(mediaType));
            }

            return mediaType;
        }

        public static UploadMediaFileType ParseMediaType(string mediaType)
        {
            mediaType = NormalizeMediaType(mediaType);
            if (mediaType == "news")
            {
                throw new ArgumentException("图文素材不使用普通素材类型。", nameof(mediaType));
            }

            return Enum.Parse<UploadMediaFileType>(mediaType, ignoreCase: true);
        }

        public static int GetOffset(int page, int pageSize)
        {
            if (page < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(page), "页码必须从 1 开始。");
            }
            if (pageSize < 1 || pageSize > MaximumPageSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(pageSize), $"每页数量必须在 1 到 {MaximumPageSize} 之间。");
            }

            var offset = ((long)page - 1) * pageSize;
            if (offset > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(page), "页码超出微信接口支持范围。");
            }

            return (int)offset;
        }

        public static string ValidateDelete(string mediaId, bool confirmed)
        {
            if (!confirmed)
            {
                throw new InvalidOperationException("删除永久素材必须明确确认。");
            }

            mediaId = mediaId?.Trim();
            if (string.IsNullOrWhiteSpace(mediaId))
            {
                throw new ArgumentException("永久素材 media_id 不能为空。", nameof(mediaId));
            }
            if (mediaId.Length > 512)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(mediaId), "永久素材 media_id 不能超过 512 个字符。");
            }

            return mediaId;
        }

        public static WeixinMediaCountResult ToCountResult(
            GetMediaCountResultJson response)
        {
            if (response == null)
            {
                return new WeixinMediaCountResult(
                    false,
                    EmptyCounts,
                    "MEDIA_API_EMPTY_RESPONSE",
                    "微信素材数量接口未返回结果。");
            }

            var success = response.ErrorCodeValue == 0;
            return new WeixinMediaCountResult(
                success,
                new WeixinMediaCounts(
                    Math.Max(0, response.image_count),
                    Math.Max(0, response.voice_count),
                    Math.Max(0, response.video_count),
                    -1,
                    Math.Max(0, response.news_count)),
                success ? null : response.ErrorCodeValue.ToString(),
                success ? null : response.errmsg ?? "微信素材数量读取失败。");
        }

        private static WeixinMediaInventoryResult ToNewsInventoryResult(
            MediaList_NewsResult response,
            string mediaType,
            int page,
            int pageSize,
            WeixinMediaCounts counts)
        {
            if (response == null)
            {
                return FailureInventory(
                    mediaType,
                    page,
                    pageSize,
                    counts,
                    "MEDIA_API_EMPTY_RESPONSE",
                    "微信图文素材列表接口未返回结果。");
            }

            if (response.ErrorCodeValue != 0)
            {
                return FailureInventory(
                    mediaType,
                    page,
                    pageSize,
                    counts,
                    response.ErrorCodeValue.ToString(),
                    response.errmsg ?? "微信图文素材列表读取失败。");
            }

            var items = (response.item ?? new List<MediaList_News_Item>())
                .Select(item =>
                {
                    var article = item.content?.news_item?.FirstOrDefault();
                    return new WeixinMediaItem(
                        item.media_id,
                        mediaType,
                        article?.title ?? item.media_id,
                        article?.url,
                        item.update_time);
                })
                .ToList();
            return CreateInventoryResult(
                mediaType,
                page,
                pageSize,
                response.total_count,
                response.item_count,
                WithCurrentTypeCount(mediaType, response.total_count, counts),
                items);
        }

        private static WeixinMediaInventoryResult ToOthersInventoryResult(
            MediaList_OthersResult response,
            string mediaType,
            int page,
            int pageSize,
            WeixinMediaCounts counts)
        {
            if (response == null)
            {
                return FailureInventory(
                    mediaType,
                    page,
                    pageSize,
                    counts,
                    "MEDIA_API_EMPTY_RESPONSE",
                    "微信素材列表接口未返回结果。");
            }

            if (response.ErrorCodeValue != 0)
            {
                return FailureInventory(
                    mediaType,
                    page,
                    pageSize,
                    counts,
                    response.ErrorCodeValue.ToString(),
                    response.errmsg ?? "微信素材列表读取失败。");
            }

            var items = (response.item ?? new List<MediaList_Others_Item>())
                .Select(item => new WeixinMediaItem(
                    item.media_id,
                    mediaType,
                    string.IsNullOrWhiteSpace(item.name) ? item.media_id : item.name,
                    item.url,
                    item.update_time))
                .ToList();
            return CreateInventoryResult(
                mediaType,
                page,
                pageSize,
                response.total_count,
                response.item_count,
                WithCurrentTypeCount(mediaType, response.total_count, counts),
                items);
        }

        private static WeixinMediaCounts WithCurrentTypeCount(
            string mediaType, int totalCount, WeixinMediaCounts counts)
        {
            totalCount = Math.Max(0, totalCount);
            return mediaType switch
            {
                "image" => counts with { ImageCount = totalCount },
                "voice" => counts with { VoiceCount = totalCount },
                "video" => counts with { VideoCount = totalCount },
                "thumb" => counts with { ThumbCount = totalCount },
                "news" => counts with { NewsCount = totalCount },
                _ => counts
            };
        }

        private static WeixinMediaInventoryResult CreateInventoryResult(
            string mediaType,
            int page,
            int pageSize,
            int totalCount,
            int itemCount,
            WeixinMediaCounts counts,
            IReadOnlyList<WeixinMediaItem> items)
            => new(
                true,
                mediaType,
                page,
                pageSize,
                Math.Max(0, totalCount),
                Math.Max(0, itemCount),
                (long)page * pageSize < Math.Max(0, totalCount),
                counts,
                items,
                null,
                null);

        private static WeixinMediaInventoryResult FailureInventory(
            string mediaType,
            int page,
            int pageSize,
            WeixinMediaCounts counts,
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
                counts,
                Array.Empty<WeixinMediaItem>(),
                errorCode,
                errorMessage);

        private static WeixinMediaOperationResult ToOperationResult(
            WxJsonResult response, string mediaId)
        {
            if (response == null)
            {
                return new WeixinMediaOperationResult(
                    false,
                    mediaId,
                    "MEDIA_API_EMPTY_RESPONSE",
                    "微信素材删除接口未返回结果。");
            }

            var success = response.ErrorCodeValue == 0;
            return new WeixinMediaOperationResult(
                success,
                mediaId,
                success ? null : response.ErrorCodeValue.ToString(),
                success ? null : response.errmsg ?? "微信永久素材删除失败。");
        }

        private async Task<MpAccount> GetOperationalAccountAsync(
            int accountId, string operatorName, string action)
        {
            try
            {
                if (accountId <= 0)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(accountId), "公众号配置必须有效。");
                }

                var account = await _accounts.GetAsync(accountId).ConfigureAwait(false);
                if (account == null)
                {
                    throw new InvalidOperationException("公众号配置不存在。");
                }
                if (!account.Enabled)
                {
                    throw new InvalidOperationException("公众号已停用。");
                }
                if (string.IsNullOrWhiteSpace(account.AppId))
                {
                    throw new InvalidOperationException("公众号 AppId 未配置。");
                }

                await _accounts.EnsureAccessTokenAsync(account).ConfigureAwait(false);
                return account;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        private Task RecordAsync(
            MpAccount account,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode)
            => _audit.RecordAsync(
                account.Id,
                PlatformType.MP,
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
                PlatformType.MP,
                operatorName,
                action,
                false,
                $"failure:{exception.GetType().Name}",
                exception.GetType().Name);

        private static readonly WeixinMediaCounts EmptyCounts = new(0, 0, 0, -1, 0);
        private static readonly WeixinMediaCounts UnknownCounts = new(-1, -1, -1, -1, -1);
    }
}
