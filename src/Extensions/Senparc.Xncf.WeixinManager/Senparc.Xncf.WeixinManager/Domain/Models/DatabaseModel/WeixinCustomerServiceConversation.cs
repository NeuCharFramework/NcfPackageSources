/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinCustomerServiceConversation.cs
    File description: Durable official-account customer service conversations

    Created by: Senparc - 20261225

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;

[Table(Register.DATABASE_PREFIX + nameof(WeixinCustomerServiceConversation))]
[Serializable]
public sealed class WeixinCustomerServiceConversation : EntityBase<int>
{
    public int MpAccountId { get; private set; }

    [Required, MaxLength(100)]
    public string OpenId { get; private set; }

    [Required, MaxLength(30)]
    public string Status { get; private set; }

    public int? AssignedAdminUserId { get; private set; }

    [MaxLength(1000)]
    public string LastMessagePreview { get; private set; }

    public int UnreadCount { get; private set; }
    public DateTime LastMessageAt { get; private set; }
    public DateTime? AssignedAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }

    private WeixinCustomerServiceConversation() { }

    public WeixinCustomerServiceConversation(
        int mpAccountId,
        string openId,
        DateTime? messageAt = null)
    {
        if (mpAccountId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(mpAccountId));
        }
        if (string.IsNullOrWhiteSpace(openId))
        {
            throw new ArgumentException("An OpenId is required.", nameof(openId));
        }

        MpAccountId = mpAccountId;
        OpenId = openId.Trim();
        Status = "open";
        LastMessagePreview = string.Empty;
        LastMessageAt = messageAt ?? DateTime.UtcNow;
        SetUpdateTime();
    }

    public void AssignTo(int? adminUserId)
    {
        if (adminUserId is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(adminUserId));
        }

        AssignedAdminUserId = adminUserId;
        AssignedAt = adminUserId.HasValue ? DateTime.UtcNow : null;
        if (string.Equals(Status, "closed", StringComparison.OrdinalIgnoreCase))
        {
            Status = "open";
            ClosedAt = null;
        }
        SetUpdateTime();
    }

    public void RecordMessage(string preview, bool fromUser)
    {
        LastMessagePreview = (preview ?? string.Empty).Trim();
        if (LastMessagePreview.Length > 1000)
        {
            LastMessagePreview = LastMessagePreview[..1000];
        }
        LastMessageAt = DateTime.UtcNow;
        if (fromUser)
        {
            UnreadCount++;
        }
        if (string.Equals(Status, "closed", StringComparison.OrdinalIgnoreCase))
        {
            Status = "open";
            ClosedAt = null;
        }
        SetUpdateTime();
    }

    public void MarkRead()
    {
        UnreadCount = 0;
        SetUpdateTime();
    }

    public void Close()
    {
        Status = "closed";
        ClosedAt = DateTime.UtcNow;
        SetUpdateTime();
    }

    public void Reopen()
    {
        Status = "open";
        ClosedAt = null;
        SetUpdateTime();
    }
}
