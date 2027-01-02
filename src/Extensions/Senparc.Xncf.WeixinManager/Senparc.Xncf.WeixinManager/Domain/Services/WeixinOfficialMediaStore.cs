/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinOfficialMediaStore.cs
    File description: Local file cache for official-account media previews.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.Extensions.Hosting;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>Stores official-account media files below the host App_Data directory.</summary>
    public sealed class WeixinOfficialMediaStore
    {
        private readonly string _rootPath;

        public WeixinOfficialMediaStore(IHostEnvironment environment)
        {
            _rootPath = Path.Combine(
                environment.ContentRootPath,
                "App_Data",
                "WeixinManager",
                "OfficialMedia");
        }

        public async Task<string> SaveAsync(
            int accountId,
            string identity,
            string fileName,
            byte[] bytes,
            CancellationToken cancellationToken = default)
        {
            if (bytes == null || bytes.Length == 0)
            {
                throw new ArgumentException("素材内容不能为空。", nameof(bytes));
            }

            var storageKey = BuildStorageKey(accountId, identity, fileName);
            var fullPath = GetFullPath(storageKey);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            await File.WriteAllBytesAsync(fullPath, bytes, cancellationToken).ConfigureAwait(false);
            return storageKey;
        }

        public bool TryGetFile(string storageKey, out string fullPath)
        {
            fullPath = null;
            if (string.IsNullOrWhiteSpace(storageKey))
            {
                return false;
            }

            try
            {
                fullPath = GetFullPath(storageKey);
                return File.Exists(fullPath);
            }
            catch
            {
                fullPath = null;
                return false;
            }
        }

        public void Delete(string storageKey)
        {
            if (TryGetFile(storageKey, out var fullPath))
            {
                File.Delete(fullPath);
            }
        }

        public static string DetectContentType(byte[] bytes, string fallback = "application/octet-stream")
        {
            if (bytes == null || bytes.Length < 3)
            {
                return fallback;
            }

            if (bytes.Length >= 8
                && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
            {
                return "image/png";
            }
            if (bytes[0] == 0xFF && bytes[1] == 0xD8)
            {
                return "image/jpeg";
            }
            if (bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46)
            {
                return "image/gif";
            }
            if (bytes[0] == 0x42 && bytes[1] == 0x4D)
            {
                return "image/bmp";
            }

            return fallback;
        }

        public static string GuessExtension(string contentType, string fileName)
        {
            var extension = Path.GetExtension(fileName);
            if (!string.IsNullOrWhiteSpace(extension))
            {
                return extension.ToLowerInvariant();
            }

            return contentType?.ToLowerInvariant() switch
            {
                "image/png" => ".png",
                "image/jpeg" => ".jpg",
                "image/gif" => ".gif",
                "image/bmp" => ".bmp",
                "audio/mpeg" => ".mp3",
                "audio/amr" => ".amr",
                "video/mp4" => ".mp4",
                _ => ".bin"
            };
        }

        private string BuildStorageKey(int accountId, string identity, string fileName)
        {
            var safeAccountId = accountId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity ?? string.Empty)))
                .ToLowerInvariant();
            var extension = GuessExtension(null, fileName);
            return $"{safeAccountId}/{hash}{extension}";
        }

        private string GetFullPath(string storageKey)
        {
            var normalized = storageKey.Replace('\\', '/').TrimStart('/');
            var root = Path.GetFullPath(_rootPath);
            var fullPath = Path.GetFullPath(Path.Combine(root, normalized));
            if (!fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("非法的公众号素材存储路径。");
            }

            return fullPath;
        }
    }
}
