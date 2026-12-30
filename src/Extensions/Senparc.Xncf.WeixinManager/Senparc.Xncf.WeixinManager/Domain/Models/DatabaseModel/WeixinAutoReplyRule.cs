/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinAutoReplyRule.cs
    File description: Stores official-account auto-reply rules.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel
{
    [Table(Register.DATABASE_PREFIX + nameof(WeixinAutoReplyRule))]
    [Serializable]
    public class WeixinAutoReplyRule : EntityBase<int>
    {
        public int MpAccountId { get; private set; }

        [Required, MaxLength(120)]
        public string Name { get; private set; }

        [Required, MaxLength(30)]
        public string TriggerType { get; private set; }

        [MaxLength(1000)]
        public string Keywords { get; private set; }

        [Required, MaxLength(30)]
        public string ReplyType { get; private set; }

        [Required]
        public string ReplyContent { get; private set; }

        public int Priority { get; private set; }
        public bool Enabled { get; private set; }

        private WeixinAutoReplyRule() { }

        public WeixinAutoReplyRule(int mpAccountId, string name, string triggerType,
            string keywords, string replyType, string replyContent, int priority, bool enabled)
        {
            MpAccountId = mpAccountId;
            Name = name?.Trim();
            TriggerType = triggerType?.Trim();
            Keywords = keywords?.Trim();
            ReplyType = replyType?.Trim();
            ReplyContent = replyContent ?? string.Empty;
            Priority = priority;
            Enabled = enabled;
            SetUpdateTime();
        }

        public void Update(string name, string triggerType, string keywords, string replyType,
            string replyContent, int priority, bool enabled)
        {
            Name = name?.Trim();
            TriggerType = triggerType?.Trim();
            Keywords = keywords?.Trim();
            ReplyType = replyType?.Trim();
            ReplyContent = replyContent ?? string.Empty;
            Priority = priority;
            Enabled = enabled;
            SetUpdateTime();
        }
    }
}
