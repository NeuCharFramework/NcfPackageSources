/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinMessageRecord.cs
    File description: Stores official-account inbound message records.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel
{
    [Table(Register.DATABASE_PREFIX + nameof(WeixinMessageRecord))]
    [Serializable]
    public class WeixinMessageRecord : EntityBase<int>
    {
        public int MpAccountId { get; private set; }

        [Required, MaxLength(100)]
        public string OpenId { get; private set; }

        [Required, MaxLength(30)]
        public string MessageType { get; private set; }

        [MaxLength(50)]
        public string EventType { get; private set; }

        [MaxLength(4000)]
        public string Content { get; private set; }

        [MaxLength(30)]
        public string ProcessingStatus { get; private set; }

        [MaxLength(1000)]
        public string ErrorMessage { get; private set; }

        public DateTime ReceivedAt { get; private set; }
        public DateTime? ProcessedAt { get; private set; }

        private WeixinMessageRecord() { }

        public WeixinMessageRecord(int mpAccountId, string openId, string messageType,
            string eventType, string content)
        {
            MpAccountId = mpAccountId;
            OpenId = openId?.Trim();
            MessageType = messageType?.Trim();
            EventType = eventType?.Trim();
            Content = content;
            ProcessingStatus = "received";
            ReceivedAt = DateTime.UtcNow;
            SetUpdateTime();
        }

        public void MarkProcessed()
        {
            ProcessingStatus = "processed";
            ProcessedAt = DateTime.UtcNow;
            SetUpdateTime();
        }

        public void MarkFailed(string errorMessage)
        {
            ProcessingStatus = "failed";
            ErrorMessage = errorMessage?.Trim();
            ProcessedAt = DateTime.UtcNow;
            SetUpdateTime();
        }
    }
}
