/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinMenuVersion.cs
    File description: Stores versioned official-account menu drafts.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel
{
    [Table(Register.DATABASE_PREFIX + nameof(WeixinMenuVersion))]
    [Serializable]
    public class WeixinMenuVersion : EntityBase<int>
    {
        public int MpAccountId { get; private set; }
        public int VersionNo { get; private set; }

        [Required]
        public string MenuJson { get; private set; }

        [Required, MaxLength(30)]
        public string Status { get; private set; }

        [MaxLength(100)]
        public string OperatorName { get; private set; }

        [MaxLength(1000)]
        public string ErrorMessage { get; private set; }

        public DateTime? PublishedAt { get; private set; }

        private WeixinMenuVersion()
        {
        }

        public WeixinMenuVersion(int mpAccountId, int versionNo, string menuJson, string operatorName)
        {
            MpAccountId = mpAccountId;
            VersionNo = versionNo;
            MenuJson = menuJson;
            Status = "draft";
            OperatorName = operatorName?.Trim();
            SetUpdateTime();
        }

        public void MarkPublished()
        {
            Status = "published";
            PublishedAt = DateTime.UtcNow;
            ErrorMessage = null;
            SetUpdateTime();
        }

        public void MarkFailed(string errorMessage)
        {
            Status = "failed";
            ErrorMessage = errorMessage?.Trim();
            SetUpdateTime();
        }
    }
}
