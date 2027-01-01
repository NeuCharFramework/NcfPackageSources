/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinMediaSyncComparer.cs
    File description: Page-level local and remote media comparison.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public static class WeixinMediaSyncStates
    {
        public const string Synced = "synced";
        public const string Different = "different";
        public const string RemoteOnly = "remote-only";
        public const string LocalOnly = "local-only";
        public const string LocalFallback = "local-fallback";
    }

    public sealed record WeixinMediaLocalSnapshot(
        int LocalId,
        string MediaId,
        string MediaType,
        string Name,
        string Url,
        string StorageKey,
        bool HasLocalFile);

    public sealed record WeixinMediaComparedItem(
        string MediaId,
        string MediaType,
        string Name,
        string Url,
        long UpdateTime,
        string SyncState,
        int? LocalId,
        bool HasLocalFile,
        bool CanPreview);

    /// <summary>
    /// Compares one remote page with local records using media_id as the match key.
    /// Both sides are ordered by update time descending before the merge.
    /// </summary>
    public static class WeixinMediaSyncComparer
    {
        public static IReadOnlyList<WeixinMediaComparedItem> ComparePage(
            IReadOnlyList<WeixinMediaItem> remoteItems,
            IReadOnlyList<WeixinMediaLocalSnapshot> localItems,
            IReadOnlyCollection<string> knownRemoteMediaIds,
            bool includeLocalOnly)
        {
            var remote = (remoteItems ?? Array.Empty<WeixinMediaItem>())
                .OrderByDescending(z => z.UpdateTime)
                .ThenBy(z => z.MediaId, StringComparer.Ordinal)
                .ToList();
            var local = (localItems ?? Array.Empty<WeixinMediaLocalSnapshot>())
                .Where(z => !string.IsNullOrWhiteSpace(z.MediaId))
                .GroupBy(z => z.MediaId, StringComparer.Ordinal)
                .ToDictionary(z => z.Key, z => z.First(), StringComparer.Ordinal);

            var compared = new List<WeixinMediaComparedItem>();
            foreach (var item in remote)
            {
                local.TryGetValue(item.MediaId ?? string.Empty, out var localItem);
                compared.Add(CreateRemoteItem(item, localItem));
            }

            if (!includeLocalOnly)
            {
                return compared;
            }

            var remoteIds = new HashSet<string>(
                knownRemoteMediaIds ?? remote.Select(z => z.MediaId).Where(z => !string.IsNullOrWhiteSpace(z)),
                StringComparer.Ordinal);
            foreach (var localItem in local.Values
                .Where(z => !remoteIds.Contains(z.MediaId))
                .OrderBy(z => z.Name, StringComparer.OrdinalIgnoreCase))
            {
                compared.Add(new WeixinMediaComparedItem(
                    localItem.MediaId,
                    localItem.MediaType,
                    localItem.Name,
                    localItem.Url,
                    0,
                    WeixinMediaSyncStates.LocalOnly,
                    localItem.LocalId,
                    localItem.HasLocalFile,
                    CanPreview(localItem.MediaType, localItem.HasLocalFile, localItem.MediaId)));
            }

            return compared;
        }

        public static string ResolveState(WeixinMediaItem remote, WeixinMediaLocalSnapshot local)
        {
            if (remote == null && local == null)
            {
                throw new ArgumentNullException(nameof(remote));
            }
            if (remote == null)
            {
                return WeixinMediaSyncStates.LocalOnly;
            }
            if (local == null)
            {
                return WeixinMediaSyncStates.RemoteOnly;
            }

            var nameDiffers = !NamesMatch(remote.Name, local.Name);
            var urlDiffers = !string.IsNullOrWhiteSpace(remote.Url)
                && !string.IsNullOrWhiteSpace(local.Url)
                && !string.Equals(Normalize(remote.Url), Normalize(local.Url), StringComparison.OrdinalIgnoreCase);
            if (nameDiffers || urlDiffers || (RequiresLocalFile(remote.MediaType) && !local.HasLocalFile))
            {
                return WeixinMediaSyncStates.Different;
            }

            return WeixinMediaSyncStates.Synced;
        }

        public static bool RequiresLocalFile(string mediaType)
            => mediaType is "image" or "thumb" or "article-cover" or "article-image";

        public static bool CanPreview(string mediaType, bool hasLocalFile, string mediaId)
            => RequiresLocalFile(mediaType) && (!string.IsNullOrWhiteSpace(mediaId) || hasLocalFile);

        private static WeixinMediaComparedItem CreateRemoteItem(
            WeixinMediaItem remote, WeixinMediaLocalSnapshot local)
        {
            var state = ResolveState(remote, local);
            return new WeixinMediaComparedItem(
                remote.MediaId,
                remote.MediaType,
                remote.Name,
                remote.Url,
                remote.UpdateTime,
                state,
                local?.LocalId,
                local?.HasLocalFile ?? false,
                CanPreview(remote.MediaType, local?.HasLocalFile ?? false, remote.MediaId));
        }

        private static bool NamesMatch(string remoteName, string localName)
        {
            var remote = Normalize(remoteName);
            var local = Normalize(localName);
            if (string.Equals(remote, local, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var remoteStem = System.IO.Path.GetFileNameWithoutExtension(remote);
            var localStem = System.IO.Path.GetFileNameWithoutExtension(local);
            return string.Equals(remoteStem, local, StringComparison.OrdinalIgnoreCase)
                || string.Equals(localStem, remote, StringComparison.OrdinalIgnoreCase)
                || string.Equals(remoteStem, localStem, StringComparison.OrdinalIgnoreCase);
        }

        private static string Normalize(string value) => value?.Trim() ?? string.Empty;
    }
}
