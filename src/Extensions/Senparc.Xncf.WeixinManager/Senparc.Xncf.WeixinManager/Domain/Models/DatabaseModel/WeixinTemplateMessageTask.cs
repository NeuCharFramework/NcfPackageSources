/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinTemplateMessageTask.cs
    File description: Stores official-account template-message tasks.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel
{
    [Table(Register.DATABASE_PREFIX + nameof(WeixinTemplateMessageTask))]
    [Serializable]
    public class WeixinTemplateMessageTask : EntityBase<int>
    {
        public int MpAccountId { get; private set; }

        [Required, MaxLength(100)]
        public string OpenId { get; private set; }

        [Required, MaxLength(200)]
        public string TemplateId { get; private set; }

        [MaxLength(2000)]
        public string Url { get; private set; }

        [Required]
        public string DataJson { get; private set; }

        [Required, MaxLength(30)]
        public string Status { get; private set; }

        [MaxLength(100)]
        public string RemoteMessageId { get; private set; }

        [MaxLength(1000)]
        public string ErrorMessage { get; private set; }

        [MaxLength(100)]
        public string OperatorName { get; private set; }

        public DateTime? SentAt { get; private set; }

        private WeixinTemplateMessageTask() { }

        public WeixinTemplateMessageTask(int mpAccountId, string openId, string templateId,
            string url, string dataJson, string operatorName)
        {
            MpAccountId = mpAccountId;
            OpenId = openId?.Trim();
            TemplateId = templateId?.Trim();
            Url = url?.Trim();
            DataJson = dataJson ?? string.Empty;
            Status = "pending";
            OperatorName = operatorName?.Trim();
            SetUpdateTime();
        }

        public void MarkSent(string remoteMessageId)
        {
            Status = "sent";
            RemoteMessageId = remoteMessageId?.Trim();
            SentAt = DateTime.UtcNow;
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
