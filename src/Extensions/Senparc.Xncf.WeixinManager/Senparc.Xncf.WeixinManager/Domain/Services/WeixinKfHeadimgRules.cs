/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinKfHeadimgRules.cs
    File description: Validation rules for official-account customer-service avatars.

    Created by: Senparc - 20261231

----------------------------------------------------------------*/

using System;
using System.IO;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Applies official Weixin limits for customer-service avatar uploads.
    /// </summary>
    public static class WeixinKfHeadimgRules
    {
        public const int MaxBytes = 2 * 1024 * 1024;

        public static void Validate(string fileName, long length)
        {
            var extension = Path.GetExtension(fileName ?? string.Empty);
            if (!string.Equals(extension, ".jpg", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(extension, ".jpeg", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(extension, ".png", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Kf.HeadimgInvalid", "Upload a JPG or PNG avatar."));
            }

            if (length <= 0 || length > MaxBytes)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Kf.HeadimgTooLarge", "The avatar must be between 1 byte and 2 MB."));
            }
        }
    }
}
