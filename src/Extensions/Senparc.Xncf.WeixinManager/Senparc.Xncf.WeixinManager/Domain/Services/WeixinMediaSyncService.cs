/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinMediaSyncService.cs
    File description: Local and remote official-account media synchronization.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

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
        bool RemoteAvailable,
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
                accountId, mediaType, page, pageSize, operatorName, includeCounts: page == 1)
                .ConfigureAwait(false);
            var localAssets = await LoadLocalAssetsAsync(accountId).ConfigureAwait(false);
            var localSnapshots = localAssets.Select(ToSnapshot).ToList();
            if (!remote.Success)
            {
                return CreateLocalFallbackResult(
                    remote.MediaType,
                    remote.Page,
                    remote.PageSize,
                    localSnapshots,
                    GetLocalCounts(localAssets),
                    remote.ErrorCode,
                    remote.ErrorMessage);
            }

            var localTypes = LocalTypesFor(remote.MediaType);
            localSnapshots = localSnapshots
                .Where(z => localTypes.Contains(z.MediaType))
                .ToList();
            var includeLocalOnly = remote.TotalCount <= remote.PageSize && page == 1;

            var compared = WeixinMediaSyncComparer.ComparePage(
                remote.Items, localSnapshots, null, includeLocalOnly);

            await PersistRemoteMetadataAsync(accountId, remote.Items, localAssets)
                .ConfigureAwait(false);

            return new WeixinMediaSyncPageResult(
                true,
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

        internal static WeixinMediaSyncPageResult CreateLocalFallbackResult(
            string mediaType,
            int page,
            int pageSize,
            IReadOnlyList<WeixinMediaLocalSnapshot> localSnapshots,
            WeixinMediaCounts counts,
            string errorCode,
            string errorMessage)
        {
            WeixinMediaInventoryService.GetOffset(page, pageSize);
            var localTypes = LocalTypesFor(mediaType);
            var matchingItems = (localSnapshots ?? Array.Empty<WeixinMediaLocalSnapshot>())
                .Where(z => localTypes.Contains(z.MediaType))
                .OrderBy(z => z.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(z => z.LocalId)
                .ToList();
            var pageItems = matchingItems
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(z => new WeixinMediaComparedItem(
                    z.MediaId,
                    z.MediaType,
                    z.Name,
                    z.Url,
                    0,
                    WeixinMediaSyncStates.LocalFallback,
                    z.LocalId,
                    z.HasLocalFile,
                    WeixinMediaSyncComparer.RequiresLocalFile(z.MediaType) && z.HasLocalFile))
                .ToList();

            return new WeixinMediaSyncPageResult(
                true,
                false,
                mediaType,
                page,
                pageSize,
                matchingItems.Count,
                (long)page * pageSize < matchingItems.Count,
                false,
                counts,
                pageItems,
                errorCode,
                errorMessage);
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

        private async Task<List<WeixinMediaAsset>> LoadLocalAssetsAsync(int accountId)
            => (await _assets.GetFullListAsync(
                    z => z.MpAccountId == accountId && z.Status == "active")
                .ConfigureAwait(false))
                .ToList();

        private static WeixinMediaCounts GetLocalCounts(IReadOnlyList<WeixinMediaAsset> assets)
        {
            var localAssets = assets ?? Array.Empty<WeixinMediaAsset>();
            return new WeixinMediaCounts(
                localAssets.Count(z => LocalTypesFor("image").Contains(z.MediaType)),
                localAssets.Count(z => LocalTypesFor("voice").Contains(z.MediaType)),
                localAssets.Count(z => LocalTypesFor("video").Contains(z.MediaType)),
                localAssets.Count(z => LocalTypesFor("thumb").Contains(z.MediaType)),
                localAssets.Count(z => LocalTypesFor("news").Contains(z.MediaType)));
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
