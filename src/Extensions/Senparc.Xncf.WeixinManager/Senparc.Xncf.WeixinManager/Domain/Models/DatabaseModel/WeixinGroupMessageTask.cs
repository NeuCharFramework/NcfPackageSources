/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinGroupMessageTask.cs
    File description: Stores official-account group-message tasks.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel
{
    [Table(Register.DATABASE_PREFIX + nameof(WeixinGroupMessageTask))]
    [Serializable]
    public class WeixinGroupMessageTask : EntityBase<int>
    {
        public int MpAccountId { get; private set; }

        [Required, MaxLength(120)]
        public string Name { get; private set; }

        [Required, MaxLength(30)]
        public string TargetType { get; private set; }

        [MaxLength(200)]
        public string TargetValue { get; private set; }

        public bool IsToAll { get; private set; }

        public string TargetOpenIds { get; private set; }

        public bool SendIgnoreReprint { get; private set; }

        [MaxLength(32)]
        public string ClientMessageId { get; private set; }

        [Required, MaxLength(30)]
        public string MessageType { get; private set; }

        [Required, MaxLength(500)]
        public string MediaId { get; private set; }

        [Required, MaxLength(30)]
        public string Status { get; private set; }

        [MaxLength(100)]
        public string RemoteMessageId { get; private set; }

        [MaxLength(1000)]
        public string ErrorMessage { get; private set; }

        [MaxLength(100)]
        public string OperatorName { get; private set; }

        public DateTime? SubmittedAt { get; private set; }

        private WeixinGroupMessageTask() { }

        public WeixinGroupMessageTask(int mpAccountId, string name, string targetType,
            string targetValue, string messageType, string mediaId, string operatorName,
            string targetOpenIds = null, bool isToAll = false,
            bool sendIgnoreReprint = false, string clientMessageId = null)
        {
            MpAccountId = mpAccountId;
            Name = name?.Trim();
            TargetType = WeixinGroupMessageTargetRules.NormalizeTargetType(targetType);
            TargetValue = targetValue?.Trim();
            TargetOpenIds = targetOpenIds?.Trim();
            IsToAll = isToAll;
            MessageType = messageType?.Trim();
            MediaId = mediaId?.Trim();
            SendIgnoreReprint = sendIgnoreReprint;
            ClientMessageId = WeixinGroupMessageTargetRules.NormalizeClientMessageId(clientMessageId);
            Status = "draft";
            OperatorName = operatorName?.Trim();
            SetUpdateTime();
        }

        public void MarkSubmitted(string remoteMessageId)
        {
            Status = "submitted";
            RemoteMessageId = remoteMessageId?.Trim();
            SubmittedAt = DateTime.UtcNow;
            SetUpdateTime();
        }

        public void MarkFailed(string errorMessage)
        {
            Status = "failed";
            ErrorMessage = errorMessage?.Trim();
            SetUpdateTime();
        }

        public void RecordRemoteStatus(string remoteStatus)
        {
            if (string.IsNullOrWhiteSpace(remoteStatus))
            {
                throw new ArgumentException("微信群发状态不能为空。", nameof(remoteStatus));
            }

            remoteStatus = remoteStatus.Trim();
            if (remoteStatus.Length > 30)
            {
                throw new ArgumentOutOfRangeException(nameof(remoteStatus),
                    "微信群发状态长度不能超过 30 个字符。");
            }

            Status = remoteStatus;
            ErrorMessage = null;
            SetUpdateTime();
        }
    }
}
