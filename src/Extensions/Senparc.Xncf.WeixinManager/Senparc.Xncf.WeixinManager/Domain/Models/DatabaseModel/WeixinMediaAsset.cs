/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinMediaAsset.cs
    File description: Stores media metadata used by official-account operations.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel
{
    /// <summary>Stores local metadata for a media item belonging to one public account.</summary>
    [Table(Register.DATABASE_PREFIX + nameof(WeixinMediaAsset))]
    [Serializable]
    public class WeixinMediaAsset : EntityBase<int>
    {
        public int MpAccountId { get; private set; }

        [Required, MaxLength(30)]
        public string MediaType { get; private set; }

        [Required, MaxLength(200)]
        public string Name { get; private set; }

        [MaxLength(200)]
        public string FileName { get; private set; }

        [MaxLength(100)]
        public string ContentType { get; private set; }

        public long Size { get; private set; }

        [MaxLength(500)]
        public string RemoteMediaId { get; private set; }

        [MaxLength(2000)]
        public string RemoteUrl { get; private set; }

        [MaxLength(500)]
        public string StorageKey { get; private set; }

        [Required, MaxLength(30)]
        public string Status { get; private set; }

        public bool IsInlineArticleImage { get; private set; }

        public DateTime? LastSyncedAt { get; private set; }

        private WeixinMediaAsset()
        {
        }

        public WeixinMediaAsset(int mpAccountId, string mediaType, string name, string fileName,
            string contentType, long size, string remoteMediaId, string remoteUrl, bool isInlineArticleImage)
        {
            MpAccountId = mpAccountId;
            MediaType = mediaType?.Trim();
            Name = name?.Trim();
            FileName = fileName?.Trim();
            ContentType = contentType?.Trim();
            Size = size;
            RemoteMediaId = remoteMediaId?.Trim();
            RemoteUrl = remoteUrl?.Trim();
            Status = "active";
            IsInlineArticleImage = isInlineArticleImage;
            LastSyncedAt = DateTime.UtcNow;
        }

        public void MarkFailed()
        {
            Status = "failed";
            LastSyncedAt = DateTime.UtcNow;
            SetUpdateTime();
        }

        /// <summary>Marks the local record inactive after the remote material is deleted.</summary>
        public void MarkInactive()
        {
            Status = "inactive";
            LastSyncedAt = DateTime.UtcNow;
            SetUpdateTime();
        }

        /// <summary>Applies the latest remote metadata snapshot used by page-level comparison.</summary>
        public void ApplyRemoteSnapshot(string name, string remoteUrl, string mediaType)
        {
            if (!string.IsNullOrWhiteSpace(name))
            {
                Name = name.Trim();
            }
            if (!string.IsNullOrWhiteSpace(remoteUrl))
            {
                RemoteUrl = remoteUrl.Trim();
            }
            if (!string.IsNullOrWhiteSpace(mediaType))
            {
                MediaType = mediaType.Trim();
            }
            Status = "active";
            LastSyncedAt = DateTime.UtcNow;
            SetUpdateTime();
        }

        /// <summary>Records the local file cache created after upload or remote download.</summary>
        public void AttachLocalFile(string storageKey, string fileName, string contentType, long size)
        {
            StorageKey = storageKey?.Trim();
            if (!string.IsNullOrWhiteSpace(fileName))
            {
                FileName = fileName.Trim();
            }
            if (!string.IsNullOrWhiteSpace(contentType))
            {
                ContentType = contentType.Trim();
            }
            if (size > 0)
            {
                Size = size;
            }
            LastSyncedAt = DateTime.UtcNow;
            SetUpdateTime();
        }
    }
}
