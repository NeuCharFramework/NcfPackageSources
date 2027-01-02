/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinTemporaryMediaRules.cs
    File description: Validation rules for official-account temporary media.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using System;
using System.IO;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Applies official Weixin size and type limits for temporary media.
    /// </summary>
    public static class WeixinTemporaryMediaRules
    {
        public static string NormalizeType(string mediaType)
        {
            var value = (mediaType ?? string.Empty).Trim().ToLowerInvariant();
            if (value is "image" or "voice" or "video" or "thumb")
            {
                return value;
            }

            throw new InvalidOperationException(WeixinManagerResource.Get(
                "Media.TemporaryTypeInvalid", "Choose image, voice, video, or thumb."));
        }

        public static void ValidateUpload(string mediaType, string fileName, long length)
        {
            var type = NormalizeType(mediaType);
            if (string.IsNullOrWhiteSpace(fileName) || length <= 0)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Media.TemporaryInvalid", "Choose a temporary media file."));
            }

            var extension = Path.GetExtension(fileName).TrimStart('.').ToLowerInvariant();
            var maxBytes = type switch
            {
                "image" => 10L * 1024 * 1024,
                "voice" => 2L * 1024 * 1024,
                "video" => 10L * 1024 * 1024,
                _ => 64L * 1024
            };
            var allowed = type switch
            {
                "image" => extension is "png" or "jpeg" or "jpg" or "gif",
                "voice" => extension is "amr" or "mp3",
                "video" => extension is "mp4",
                _ => extension is "jpg" or "jpeg"
            };

            if (!allowed || length > maxBytes)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Media.TemporaryInvalid", "The temporary media file type or size is not allowed."));
            }
        }

        public static string RequireMediaId(string mediaId)
        {
            var value = (mediaId ?? string.Empty).Trim();
            if (value.Length == 0 || value.Length > 128)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Media.TemporaryMediaIdRequired", "Enter a temporary media ID."));
            }

            return value;
        }
    }
}
