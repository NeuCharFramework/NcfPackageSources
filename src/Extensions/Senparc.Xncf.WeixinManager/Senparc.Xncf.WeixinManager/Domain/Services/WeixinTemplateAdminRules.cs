/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinTemplateAdminRules.cs
    File description: Validation rules for official-account template administration.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using System;
using System.Text.RegularExpressions;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Applies official Weixin limits for template library IDs and industry codes.
    /// </summary>
    public static class WeixinTemplateAdminRules
    {
        public const int MinIndustryCode = 1;
        public const int MaxIndustryCode = 41;
        private static readonly Regex ShortIdPattern = new("^[A-Za-z0-9_]{2,64}$", RegexOptions.Compiled);

        public static string NormalizeShortId(string templateIdShort)
        {
            var value = (templateIdShort ?? string.Empty).Trim();
            if (!ShortIdPattern.IsMatch(value))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.TemplateShortIdInvalid", "Enter a template library ID such as TM00015."));
            }

            return value;
        }

        public static string NormalizeTemplateId(string templateId)
        {
            var value = (templateId ?? string.Empty).Trim();
            if (value.Length == 0 || value.Length > 128)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.TemplateIdRequired", "Enter or select a template ID."));
            }

            return value;
        }

        public static int NormalizeIndustry(int industryCode)
        {
            if (industryCode < MinIndustryCode || industryCode > MaxIndustryCode)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.IndustryInvalid", "Industry code must be between 1 and 41."));
            }

            return industryCode;
        }
    }
}
