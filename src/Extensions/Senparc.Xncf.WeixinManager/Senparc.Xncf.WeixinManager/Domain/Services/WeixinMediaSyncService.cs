/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinMediaSyncService.cs
    File description: Local and remote official-account media synchronization.

    Created by: Senparc - 20261231

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed record WeixinMediaSyncPageResult(
        bool Success,
        string MediaType,
        int Page,
        int PageSize,
        int TotalCount,
        bool HasMore,
        bool LocalOnlyIncluded,
        WeixinMediaCounts Counts,
        IReadOnlyList<WeixinMediaComparedItem> Items,
        string ErrorCode,
        string ErrorMessage);

    public sealed record WeixinMediaPreviewResult(
        bool Success,
        byte[] Content,
        string ContentType,
        string FileName,
        string SyncState,
        string ErrorMessage);

    /// <summary>
    /// Compares the current remote page with local records, caches preview files,
    /// and always lets the Senparc SDK resolve AccessToken from AppId.
    /// </summary>
    public sealed class WeixinMediaSyncService
    {
        public const int FullCompareLimit = 200;

        private readonly WeixinMediaInventoryService _inventory;
        private readonly IWeixinMediaAccountProvider _accounts;
        private readonly IWeixinMediaApiClient _api;
        private readonly ServiceBase<WeixinMediaAsset> _assets;
        private readonly WeixinOfficialMediaStore _store;
        private readonly IWeixinMediaAuditSink _audit;

        public WeixinMediaSyncService(
            WeixinMediaInventoryService inventory,
            IWeixinMediaAccountProvider accounts,
            IWeixinMediaApiClient api,
            ServiceBase<WeixinMediaAsset> assets,
            WeixinOfficialMediaStore store,
            IWeixinMediaAuditSink audit)
        {
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _api = api ?? throw new ArgumentNullException(nameof(api));
            _assets = assets ?? throw new ArgumentNullException(nameof(assets));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        }

        public async Task<WeixinMediaSyncPageResult> ListComparedAsync(
            int accountId,
            string mediaType,
            int page,
            int pageSize,
            string operatorName)
        {
            var remote = await _inventory.ListAsync(
                accountId, mediaType, page, pageSize, operatorName).ConfigureAwait(false);
            if (!remote.Success)
            {
                return new WeixinMediaSyncPageResult(
                    false, remote.MediaType, remote.Page, remote.PageSize, remote.TotalCount,
                    remote.HasMore, false, remote.Counts, Array.Empty<WeixinMediaComparedItem>(),
                    remote.ErrorCode, remote.ErrorMessage);
            }

            var localAssets = await LoadLocalAssetsAsync(accountId, remote.MediaType)
                .ConfigureAwait(false);
            var localSnapshots = localAssets.Select(ToSnapshot).ToList();
            var includeLocalOnly = remote.TotalCount <= FullCompareLimit && page == 1;
            HashSet<string> knownRemoteIds = null;
            if (includeLocalOnly)
            {
                knownRemoteIds = await CollectRemoteMediaIdsAsync(
                    accountId, remote, operatorName).ConfigureAwait(false);
            }

            var compared = WeixinMediaSyncComparer.ComparePage(
                remote.Items, localSnapshots, knownRemoteIds, includeLocalOnly);

            await PersistRemoteMetadataAsync(accountId, remote.Items, localAssets)
                .ConfigureAwait(false);

            return new WeixinMediaSyncPageResult(
                true,
                remote.MediaType,
                remote.Page,
                remote.PageSize,
                remote.TotalCount,
                remote.HasMore,
                includeLocalOnly,
                remote.Counts,
                compared,
                null,
                null);
        }

        public async Task<WeixinMediaPreviewResult> GetPreviewAsync(
            int accountId, string mediaId, string operatorName)
        {
            var normalizedMediaId = WeixinMediaInventoryService.ValidateDelete(mediaId, true);
            var account = await GetOperationalAccountAsync(accountId).ConfigureAwait(false);
            var local = await FindLocalAsync(accountId, normalizedMediaId).ConfigureAwait(false);
            if (local != null && _store.TryGetFile(local.StorageKey, out var localPath))
            {
                var bytes = await File.ReadAllBytesAsync(localPath).ConfigureAwait(false);
                return new WeixinMediaPreviewResult(
                    true,
                    bytes,
                    string.IsNullOrWhiteSpace(local.ContentType)
                        ? WeixinOfficialMediaStore.DetectContentType(bytes)
                        : local.ContentType,
                    local.FileName ?? local.Name,
                    WeixinMediaSyncStates.Synced,
                    null);
            }

            var download = await _api.DownloadAsync(
                account.AppId, normalizedMediaId, WeixinMediaInventoryService.DefaultTimeout)
                .ConfigureAwait(false);
            if (!download.Success)
            {
                await _audit.RecordAsync(
                    account.Id, PlatformType.MP, operatorName,
                    "official-account.media.preview", false,
                    $"media_id:{normalizedMediaId}", download.ErrorCode).ConfigureAwait(false);
                return new WeixinMediaPreviewResult(
                    false, Array.Empty<byte>(), null, null, null,
                    download.ErrorMessage ?? "微信永久素材下载失败。");
            }

            var fileName = (local?.FileName ?? local?.Name ?? normalizedMediaId)
                + WeixinOfficialMediaStore.GuessExtension(download.ContentType, local?.FileName);
            var storageKey = await _store.SaveAsync(
                accountId, normalizedMediaId, fileName, download.Content).ConfigureAwait(false);

            if (local == null)
            {
                local = new WeixinMediaAsset(
                    accountId,
                    "image",
                    normalizedMediaId,
                    fileName,
                    download.ContentType,
                    download.Content.LongLength,
                    normalizedMediaId,
                    null,
                    false);
            }

            local.AttachLocalFile(
                storageKey, fileName, download.ContentType, download.Content.LongLength);
            await _assets.SaveObjectAsync(local).ConfigureAwait(false);
            await _audit.RecordAsync(
                account.Id, PlatformType.MP, operatorName,
                "official-account.media.preview", true,
                $"media_id:{normalizedMediaId};cached:true", null).ConfigureAwait(false);

            return new WeixinMediaPreviewResult(
                true,
                download.Content,
                download.ContentType,
                fileName,
                WeixinMediaSyncStates.Synced,
                null);
        }

        public async Task<WeixinMediaPreviewResult> GetLocalPreviewAsync(
            int accountId, int localId)
        {
            var local = await _assets.GetObjectAsync(
                z => z.Id == localId && z.MpAccountId == accountId && z.Status == "active")
                .ConfigureAwait(false);
            if (local == null)
            {
                return new WeixinMediaPreviewResult(
                    false, Array.Empty<byte>(), null, null, null, "本地素材不存在。");
            }

            if (_store.TryGetFile(local.StorageKey, out var localPath))
            {
                var bytes = await File.ReadAllBytesAsync(localPath).ConfigureAwait(false);
                return new WeixinMediaPreviewResult(
                    true,
                    bytes,
                    string.IsNullOrWhiteSpace(local.ContentType)
                        ? WeixinOfficialMediaStore.DetectContentType(bytes)
                        : local.ContentType,
                    local.FileName ?? local.Name,
                    WeixinMediaSyncStates.Synced,
                    null);
            }

            if (!string.IsNullOrWhiteSpace(local.RemoteMediaId))
            {
                return await GetPreviewAsync(accountId, local.RemoteMediaId, null)
                    .ConfigureAwait(false);
            }

            return new WeixinMediaPreviewResult(
                false, Array.Empty<byte>(), null, null, WeixinMediaSyncStates.LocalOnly,
                "本地素材尚未缓存文件，且没有可用的 media_id。");
        }

        public async Task CacheUploadedFileAsync(
            WeixinMediaAsset asset, string localFilePath)
        {
            if (asset == null || string.IsNullOrWhiteSpace(localFilePath) || !File.Exists(localFilePath))
            {
                return;
            }

            var bytes = await File.ReadAllBytesAsync(localFilePath).ConfigureAwait(false);
            var identity = string.IsNullOrWhiteSpace(asset.RemoteMediaId)
                ? $"local-{asset.Id}-{asset.FileName}"
                : asset.RemoteMediaId;
            var storageKey = await _store.SaveAsync(
                asset.MpAccountId, identity, asset.FileName, bytes).ConfigureAwait(false);
            asset.AttachLocalFile(storageKey, asset.FileName, asset.ContentType, bytes.LongLength);
            await _assets.SaveObjectAsync(asset).ConfigureAwait(false);
        }

        public async Task MarkRemoteDeletedAsync(int accountId, string mediaId)
        {
            var local = await FindLocalAsync(accountId, mediaId).ConfigureAwait(false);
            if (local == null)
            {
                return;
            }

            _store.Delete(local.StorageKey);
            local.MarkInactive();
            await _assets.SaveObjectAsync(local).ConfigureAwait(false);
        }

        private async Task PersistRemoteMetadataAsync(
            int accountId,
            IReadOnlyList<WeixinMediaItem> remoteItems,
            IReadOnlyList<WeixinMediaAsset> localAssets)
        {
            var localByMediaId = localAssets
                .Where(z => !string.IsNullOrWhiteSpace(z.RemoteMediaId))
                .GroupBy(z => z.RemoteMediaId, StringComparer.Ordinal)
                .ToDictionary(z => z.Key, z => z.First(), StringComparer.Ordinal);

            foreach (var item in remoteItems ?? Array.Empty<WeixinMediaItem>())
            {
                if (string.IsNullOrWhiteSpace(item.MediaId))
                {
                    continue;
                }

                if (localByMediaId.TryGetValue(item.MediaId, out var local))
                {
                    var metadataState = WeixinMediaSyncComparer.ResolveState(
                        item, ToSnapshot(local) with { HasLocalFile = true });
                    if (metadataState != WeixinMediaSyncStates.Different)
                    {
                        local.ApplyRemoteSnapshot(item.Name, item.Url, item.MediaType);
                        await _assets.SaveObjectAsync(local).ConfigureAwait(false);
                    }
                    continue;
                }

                var created = new WeixinMediaAsset(
                    accountId,
                    item.MediaType,
                    string.IsNullOrWhiteSpace(item.Name) ? item.MediaId : item.Name,
                    item.Name,
                    null,
                    0,
                    item.MediaId,
                    item.Url,
                    false);
                await _assets.SaveObjectAsync(created).ConfigureAwait(false);
            }
        }

        private async Task<HashSet<string>> CollectRemoteMediaIdsAsync(
            int accountId,
            WeixinMediaInventoryResult firstPage,
            string operatorName)
        {
            var ids = new HashSet<string>(
                firstPage.Items.Select(z => z.MediaId).Where(z => !string.IsNullOrWhiteSpace(z)),
                StringComparer.Ordinal);
            var total = firstPage.TotalCount;
            var pageSize = WeixinMediaInventoryService.MaximumPageSize;
            var pages = (int)Math.Ceiling(total / (double)pageSize);
            for (var page = 1; page <= pages; page++)
            {
                if (page == firstPage.Page)
                {
                    continue;
                }

                var next = await _inventory.ListAsync(
                    accountId, firstPage.MediaType, page, pageSize, operatorName)
                    .ConfigureAwait(false);
                if (!next.Success)
                {
                    break;
                }

                foreach (var item in next.Items)
                {
                    if (!string.IsNullOrWhiteSpace(item.MediaId))
                    {
                        ids.Add(item.MediaId);
                    }
                }
            }

            return ids;
        }

        private async Task<List<WeixinMediaAsset>> LoadLocalAssetsAsync(int accountId, string mediaType)
        {
            var types = LocalTypesFor(mediaType);
            return (await _assets.GetFullListAsync(
                    z => z.MpAccountId == accountId && z.Status == "active")
                .ConfigureAwait(false))
                .Where(z => types.Contains(z.MediaType))
                .ToList();
        }

        private async Task<WeixinMediaAsset> FindLocalAsync(int accountId, string mediaId)
            => (await _assets.GetFullListAsync(
                    z => z.MpAccountId == accountId
                        && z.RemoteMediaId == mediaId
                        && z.Status == "active")
                .ConfigureAwait(false)).FirstOrDefault();

        private WeixinMediaLocalSnapshot ToSnapshot(WeixinMediaAsset asset)
            => new(
                asset.Id,
                asset.RemoteMediaId,
                asset.MediaType,
                asset.Name,
                asset.RemoteUrl,
                asset.StorageKey,
                _store.TryGetFile(asset.StorageKey, out _));

        private async Task<MpAccount> GetOperationalAccountAsync(int accountId)
        {
            var account = await _accounts.GetAsync(accountId).ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException("公众号配置不存在。");
            }
            if (!account.Enabled)
            {
                throw new InvalidOperationException("公众号已停用。");
            }

            await _accounts.EnsureAccessTokenAsync(account).ConfigureAwait(false);
            return account;
        }

        internal static HashSet<string> LocalTypesFor(string mediaType)
            => mediaType switch
            {
                "image" => new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "image", "article-cover"
                },
                "thumb" => new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "thumb" },
                "voice" => new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "voice" },
                "video" => new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "video" },
                "news" => new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "news" },
                _ => new HashSet<string>(StringComparer.OrdinalIgnoreCase) { mediaType }
            };
    }
}
