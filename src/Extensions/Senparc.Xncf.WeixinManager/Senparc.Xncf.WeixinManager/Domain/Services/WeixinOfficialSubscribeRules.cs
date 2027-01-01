/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinOfficialSubscribeRules.cs
    File description: Validation rules for official-account subscribe notices.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Newtonsoft.Json.Linq;
using System;
using System.Linq;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Applies official Weixin limits for subscribe-notice templates and sends.
    /// </summary>
    public static class WeixinOfficialSubscribeRules
    {
        public const int MinKeywords = 2;
        public const int MaxKeywords = 5;
        public const int MaxSceneDescLength = 15;

        public static int[] RequireKeywords(int[] keywords)
        {
            if (keywords == null
                || keywords.Length < MinKeywords
                || keywords.Length > MaxKeywords
                || keywords.Any(id => id <= 0)
                || keywords.Distinct().Count() != keywords.Length)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.SubscribeKeywordsInvalid",
                    "Select two to five distinct template keywords."));
            }

            return keywords;
        }

        public static string RequireSceneDesc(string sceneDesc)
        {
            var value = (sceneDesc ?? string.Empty).Trim();
            if (value.Length == 0 || value.Length > MaxSceneDescLength)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.SubscribeSceneInvalid",
                    "Enter a service scene description of 1 to 15 characters."));
            }

            return value;
        }

        public static string RequireTid(string tid)
        {
            var value = (tid ?? string.Empty).Trim();
            if (value.Length == 0 || value.Length > 32)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.SubscribeTidRequired", "Select a public template title."));
            }

            return value;
        }

        public static void RequireSend(string openId, string templateId, string dataJson)
        {
            if (string.IsNullOrWhiteSpace(openId) || openId.Trim().Length > 64)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.TemplateOpenIdRequired", "Enter or select an OpenId."));
            }

            if (string.IsNullOrWhiteSpace(templateId) || templateId.Trim().Length > 128)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.TemplateIdRequired", "Enter or select a template ID."));
            }

            JObject data;
            try
            {
                data = JObject.Parse(string.IsNullOrWhiteSpace(dataJson) ? "{}" : dataJson);
            }
            catch (Exception)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.TemplateFieldRequired", "Fill in every template field."));
            }

            if (!data.Properties().Any()
                || data.Properties().Any(property =>
                    string.IsNullOrWhiteSpace(property.Value?["value"]?.ToString())))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.TemplateFieldRequired", "Fill in every template field."));
            }
        }
    }
}
