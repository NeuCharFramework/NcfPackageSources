/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinCustomerServiceDeskRules.cs
    File description: Rules for starting official-account customer-service chats.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using System;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>Official-account custom messages stay available for 48 hours after a user interaction.</summary>
    public static class WeixinCustomerServiceDeskRules
    {
        public static readonly TimeSpan InteractionWindow = TimeSpan.FromHours(48);

        public static string NormalizeOpenId(string openId)
        {
            return (openId ?? string.Empty).Trim();
        }

        public static int? NormalizeAssigneeFilter(int? assignedAdminUserId)
        {
            return assignedAdminUserId is > 0 ? assignedAdminUserId : null;
        }

        public static DateTime? LatestInteraction(DateTime? first, DateTime? second)
        {
            if (!first.HasValue)
            {
                return second;
            }

            if (!second.HasValue)
            {
                return first;
            }

            return first.Value >= second.Value ? first : second;
        }

        public static bool CanSendCustomMessage(DateTime? lastInteractionAt, DateTime utcNow)
        {
            return lastInteractionAt.HasValue
                && utcNow - lastInteractionAt.Value <= InteractionWindow;
        }
    }

    public sealed record WeixinCustomerServiceDeskItem(
        int Id,
        string OpenId,
        string NickName,
        string Remark,
        string HeadImgUrl,
        string Status,
        int? AssignedAdminUserId,
        string LastMessagePreview,
        int UnreadCount,
        DateTime LastMessageAt,
        DateTime? LastInboundAt,
        bool CanSendCustomMessage);
}
