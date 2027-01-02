/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinArticlePublishRecord.cs
    File description: Records remote article draft and publish operations.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20270102
    Change description: Track asynchronous article publish completion callbacks.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel
{
    /// <summary>Records the result of an article operation against Weixin.</summary>
    [Table(Register.DATABASE_PREFIX + nameof(WeixinArticlePublishRecord))]
    [Serializable]
    public class WeixinArticlePublishRecord : EntityBase<int>
    {
        public int MpAccountId { get; private set; }
        public int WeixinArticleId { get; private set; }
        public int WeixinArticleVersionId { get; private set; }

        [Required, MaxLength(50)]
        public string Operation { get; private set; }

        [Required, MaxLength(30)]
        public string Status { get; private set; }

        [MaxLength(500)]
        public string RemoteMediaId { get; private set; }

        [MaxLength(500)]
        public string RemotePublishId { get; private set; }

        [MaxLength(100)]
        public string ErrorCode { get; private set; }

        [MaxLength(1000)]
        public string ErrorMessage { get; private set; }

        [MaxLength(100)]
        public string OperatorName { get; private set; }

        public DateTime? CompletedAt { get; private set; }

        private WeixinArticlePublishRecord()
        {
        }

        public WeixinArticlePublishRecord(int mpAccountId, int articleId, int versionId,
            string operation, string operatorName)
        {
            MpAccountId = mpAccountId;
            WeixinArticleId = articleId;
            WeixinArticleVersionId = versionId;
            Operation = operation?.Trim();
            Status = "running";
            OperatorName = operatorName?.Trim();
            SetUpdateTime();
        }

        public void MarkSucceeded(string remoteMediaId)
        {
            Status = "succeeded";
            RemoteMediaId = remoteMediaId?.Trim();
            CompletedAt = DateTime.UtcNow;
            SetUpdateTime();
        }

        public void MarkSubmitted(string remotePublishId)
        {
            Status = "submitted";
            RemotePublishId = remotePublishId?.Trim();
            ErrorCode = null;
            ErrorMessage = null;
            SetUpdateTime();
        }

        public void MarkCompleted(bool succeeded, string errorCode = null, string errorMessage = null)
        {
            Status = succeeded ? "succeeded" : "failed";
            ErrorCode = succeeded ? null : errorCode?.Trim();
            ErrorMessage = succeeded ? null : errorMessage?.Trim();
            CompletedAt = DateTime.UtcNow;
            SetUpdateTime();
        }

        public void MarkFailed(string errorCode, string errorMessage)
        {
            Status = "failed";
            ErrorCode = errorCode?.Trim();
            ErrorMessage = errorMessage?.Trim();
            CompletedAt = DateTime.UtcNow;
            SetUpdateTime();
        }
    }
}
