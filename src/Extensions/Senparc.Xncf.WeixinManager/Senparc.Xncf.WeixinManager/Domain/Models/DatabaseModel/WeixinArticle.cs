/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinArticle.cs
    File description: Stores an official-account article aggregate.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20270102
    Change description: Apply asynchronous article publish completion callbacks to the current version.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel
{
    /// <summary>Represents an article and its local version history.</summary>
    [Table(Register.DATABASE_PREFIX + nameof(WeixinArticle))]
    [Serializable]
    public class WeixinArticle : EntityBase<int>
    {
        public int MpAccountId { get; private set; }

        [MaxLength(64)]
        public string GroupKey { get; private set; }

        public int SortOrder { get; private set; }

        [Required, MaxLength(120)]
        public string Title { get; private set; }

        [MaxLength(60)]
        public string Author { get; private set; }

        [MaxLength(240)]
        public string Digest { get; private set; }

        [MaxLength(2000)]
        public string ContentSourceUrl { get; private set; }

        [MaxLength(30)]
        public string Status { get; private set; }

        public int CurrentVersionNo { get; private set; }

        [MaxLength(500)]
        public string RemoteMediaId { get; private set; }

        [MaxLength(500)]
        public string RemotePublishId { get; private set; }

        [MaxLength(2000)]
        public string RemoteUrl { get; private set; }

        public DateTime? LastPublishedAt { get; private set; }

        public IList<WeixinArticleVersion> Versions { get; private set; } = new List<WeixinArticleVersion>();

        private WeixinArticle()
        {
        }

        public WeixinArticle(int mpAccountId, string title)
        {
            MpAccountId = mpAccountId;
            GroupKey = Guid.NewGuid().ToString("N");
            SortOrder = 0;
            Title = title?.Trim();
            Status = "draft";
            CurrentVersionNo = 0;
            SetUpdateTime();
        }

        public void UpdateProfile(string title, string author, string digest, string contentSourceUrl)
        {
            Title = title?.Trim();
            Author = author?.Trim();
            Digest = digest?.Trim();
            ContentSourceUrl = contentSourceUrl?.Trim();
            SetUpdateTime();
        }

        public void SetCurrentVersion(int versionNo)
        {
            CurrentVersionNo = versionNo;
            Status = "draft";
            SetUpdateTime();
        }

        public void SetGroup(string groupKey, int sortOrder)
        {
            GroupKey = string.IsNullOrWhiteSpace(groupKey) ? Guid.NewGuid().ToString("N") : groupKey.Trim();
            SortOrder = Math.Max(0, sortOrder);
            SetUpdateTime();
        }

        public void MarkDraftSynced(string remoteMediaId)
        {
            RemoteMediaId = remoteMediaId?.Trim();
            Status = "remote-draft";
            SetUpdateTime();
        }

        public void MarkPublishSubmitted(string remotePublishId)
        {
            RemotePublishId = remotePublishId?.Trim();
            Status = "publishing";
            SetUpdateTime();
        }

        public void MarkPublishCompleted(bool succeeded)
        {
            Status = succeeded ? "published" : "remote-draft";
            if (succeeded)
            {
                LastPublishedAt = DateTime.UtcNow;
            }
            SetUpdateTime();
        }
    }
}
