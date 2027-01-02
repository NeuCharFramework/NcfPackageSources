/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinArticleVersion.cs
    File description: Stores one immutable local article version.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel
{
    /// <summary>Represents a versioned article body used by local editing and remote sync.</summary>
    [Table(Register.DATABASE_PREFIX + nameof(WeixinArticleVersion))]
    [Serializable]
    public class WeixinArticleVersion : EntityBase<int>
    {
        public int WeixinArticleId { get; private set; }
        public int VersionNo { get; private set; }

        [Required, MaxLength(120)]
        public string Title { get; private set; }

        [MaxLength(60)]
        public string Author { get; private set; }

        [MaxLength(240)]
        public string Digest { get; private set; }

        [Required, MaxLength(2000000)]
        public string ContentHtml { get; private set; }

        [MaxLength(500)]
        public string CoverMediaId { get; private set; }

        [MaxLength(30)]
        public string Status { get; private set; }

        [MaxLength(100)]
        public string CreatedBy { get; private set; }

        [MaxLength(300)]
        public string ChangeNote { get; private set; }

        public WeixinArticle Article { get; private set; }

        private WeixinArticleVersion()
        {
        }

        public WeixinArticleVersion(int articleId, int versionNo, string title, string author,
            string digest, string contentHtml, string coverMediaId, string createdBy, string changeNote)
        {
            WeixinArticleId = articleId;
            VersionNo = versionNo;
            Title = title?.Trim();
            Author = author?.Trim();
            Digest = digest?.Trim();
            ContentHtml = contentHtml ?? string.Empty;
            CoverMediaId = coverMediaId?.Trim();
            Status = "draft";
            CreatedBy = createdBy?.Trim();
            ChangeNote = changeNote?.Trim();
            SetUpdateTime();
        }

        public void MarkRemoteDraft()
        {
            Status = "remote-draft";
            SetUpdateTime();
        }
    }
}
