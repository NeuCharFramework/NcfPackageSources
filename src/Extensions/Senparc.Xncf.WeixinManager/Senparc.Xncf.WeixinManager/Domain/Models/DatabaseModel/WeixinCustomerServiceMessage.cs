/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinCustomerServiceMessage.cs
    File description: Durable inbound and outbound customer service messages

    Created by: Senparc - 20261225

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;

[Table(Register.DATABASE_PREFIX + nameof(WeixinCustomerServiceMessage))]
[Serializable]
public sealed class WeixinCustomerServiceMessage : EntityBase<int>
{
    public int ConversationId { get; private set; }
    public int MpAccountId { get; private set; }

    [Required, MaxLength(100)]
    public string OpenId { get; private set; }

    [Required, MaxLength(10)]
    public string Direction { get; private set; }

    [Required, MaxLength(30)]
    public string MessageType { get; private set; }

    [MaxLength(1000)]
    public string Content { get; private set; }

    [MaxLength(500)]
    public string MediaId { get; private set; }

    public int? OperatorAdminUserId { get; private set; }

    [MaxLength(100)]
    public string RemoteMessageId { get; private set; }

    [Required, MaxLength(30)]
    public string Status { get; private set; }

    [MaxLength(1000)]
    public string ErrorMessage { get; private set; }

    public DateTime MessageAt { get; private set; }

    private WeixinCustomerServiceMessage() { }

    public WeixinCustomerServiceMessage(
        int conversationId,
        int mpAccountId,
        string openId,
        string direction,
        string messageType,
        string content,
        int? operatorAdminUserId = null)
    {
        if (conversationId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(conversationId));
        }
        if (mpAccountId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(mpAccountId));
        }

        ConversationId = conversationId;
        MpAccountId = mpAccountId;
        OpenId = openId?.Trim();
        Direction = direction?.Trim();
        MessageType = messageType?.Trim();
        Content = content ?? string.Empty;
        OperatorAdminUserId = operatorAdminUserId;
        Status = "received";
        MessageAt = DateTime.UtcNow;
        SetUpdateTime();
    }

    public void MarkSent(string remoteMessageId)
    {
        Status = "sent";
        RemoteMessageId = remoteMessageId?.Trim();
        SetUpdateTime();
    }

    public void MarkFailed(string errorMessage)
    {
        Status = "failed";
        ErrorMessage = errorMessage?.Trim();
        SetUpdateTime();
    }
}
