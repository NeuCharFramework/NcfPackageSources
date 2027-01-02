/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinGroupMessageMediaPicker.cs
    File description: Maps drafts and media-library items to mass-message choices.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>One selectable media_id for official-account mass messaging.</summary>
    public sealed record WeixinGroupMessageMediaOption(
        string MediaId,
        string Name,
        string Source,
        string MessageType,
        string PreviewUrl);

    /// <summary>
    /// Builds mass-message media choices from WeChat drafts, local articles, and
    /// permanent materials that already have a remote media_id.
    /// </summary>
    public static class WeixinGroupMessageMediaPicker
    {
        public static bool IsMassSendAssetType(string mediaType)
        {
            var normalized = (mediaType ?? string.Empty).Trim().ToLowerInvariant();
            return normalized is "image" or "voice" or "video" or "news";
        }

        public static WeixinGroupMessageMediaOption FromDraft(JsonElement item)
        {
            var mediaId = ReadString(item, "media_id");
            if (string.IsNullOrWhiteSpace(mediaId))
            {
                return null;
            }

            var title = mediaId;
            if (item.TryGetProperty("content", out var content)
                && content.TryGetProperty("news_item", out var newsItems)
                && newsItems.ValueKind == JsonValueKind.Array
                && newsItems.GetArrayLength() > 0)
            {
                title = ReadString(newsItems[0], "title") ?? mediaId;
            }

            return new WeixinGroupMessageMediaOption(mediaId, title, "draft", "mpnews", null);
        }

        public static WeixinGroupMessageMediaOption FromAsset(WeixinMediaAsset asset)
        {
            if (asset == null
                || string.IsNullOrWhiteSpace(asset.RemoteMediaId)
                || !IsMassSendAssetType(asset.MediaType)
                || !string.Equals(asset.Status, "active", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var mediaType = asset.MediaType.Trim().ToLowerInvariant();
            var messageType = mediaType == "news" ? "mpnews" : mediaType;
            return new WeixinGroupMessageMediaOption(
                asset.RemoteMediaId.Trim(),
                string.IsNullOrWhiteSpace(asset.Name) ? asset.RemoteMediaId : asset.Name.Trim(),
                mediaType,
                messageType,
                asset.RemoteUrl);
        }

        public static WeixinGroupMessageMediaOption FromArticle(WeixinArticle article)
        {
            if (article == null || string.IsNullOrWhiteSpace(article.RemoteMediaId))
            {
                return null;
            }

            var status = (article.Status ?? string.Empty).Trim().ToLowerInvariant();
            if (status is "publishing" or "published" or "succeeded")
            {
                return null;
            }

            return new WeixinGroupMessageMediaOption(
                article.RemoteMediaId.Trim(),
                string.IsNullOrWhiteSpace(article.Title) ? article.RemoteMediaId : article.Title.Trim(),
                "article",
                "mpnews",
                article.RemoteUrl);
        }

        public static IReadOnlyList<WeixinGroupMessageMediaOption> Merge(
            IEnumerable<WeixinGroupMessageMediaOption> localItems,
            IEnumerable<WeixinGroupMessageMediaOption> draftItems)
        {
            var merged = new List<WeixinGroupMessageMediaOption>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in (draftItems ?? Enumerable.Empty<WeixinGroupMessageMediaOption>())
                .Concat(localItems ?? Enumerable.Empty<WeixinGroupMessageMediaOption>()))
            {
                if (item == null || string.IsNullOrWhiteSpace(item.MediaId) || !seen.Add(item.MediaId))
                {
                    continue;
                }

                merged.Add(item);
            }

            return merged;
        }

        private static string ReadString(JsonElement item, string name)
        {
            if (!item.TryGetProperty(name, out var value)
                || value.ValueKind == JsonValueKind.Null
                || value.ValueKind == JsonValueKind.Undefined)
            {
                return null;
            }

            return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
        }
    }
}
