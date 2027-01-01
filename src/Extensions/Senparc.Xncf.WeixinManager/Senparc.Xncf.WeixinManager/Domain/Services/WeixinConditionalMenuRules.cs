/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinConditionalMenuRules.cs
    File description: Validation rules for official-account personalized menus.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using System;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed record WeixinConditionalMenuMatchRule(
        string TagId,
        string Sex,
        string Country,
        string Province,
        string City,
        string ClientPlatformType,
        string Language);

    /// <summary>
    /// Applies official Weixin limits for personalized menu match rules.
    /// </summary>
    public static class WeixinConditionalMenuRules
    {
        public static WeixinConditionalMenuMatchRule RequireMatchRule(
            string tagId,
            string sex,
            string country,
            string province,
            string city,
            string clientPlatformType,
            string language)
        {
            var rule = new WeixinConditionalMenuMatchRule(
                Normalize(tagId),
                Normalize(sex),
                Normalize(country),
                Normalize(province),
                Normalize(city),
                Normalize(clientPlatformType),
                Normalize(language));

            if (rule.TagId == null && rule.Sex == null && rule.Country == null
                && rule.Province == null && rule.City == null
                && rule.ClientPlatformType == null && rule.Language == null)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Menu.MatchRuleRequired", "Enter at least one personalized menu match condition."));
            }

            return rule;
        }

        public static string RequireMenuId(string menuId)
        {
            var value = (menuId ?? string.Empty).Trim();
            if (value.Length == 0 || value.Length > 64)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Menu.ConditionalIdRequired", "Enter a personalized menu ID."));
            }

            return value;
        }

        public static string RequireUserId(string userId)
        {
            var value = (userId ?? string.Empty).Trim();
            if (value.Length == 0 || value.Length > 64)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Menu.MatchUserRequired", "Enter an OpenId or WeChat ID to test the menu."));
            }

            return value;
        }

        private static string Normalize(string value)
        {
            var trimmed = value?.Trim();
            return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
        }
    }
}
