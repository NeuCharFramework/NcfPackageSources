/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinClawMediaService.cs
    File description: WeixinClawMediaService.cs implementation and project behavior.

    Created by: Senparc - 20260930

    Modified by: Senparc - 20261005
    Change description: v0.24.9 0.24.9 Merge branch 'Developer-MAF-V3-Spark' of https://github.com/NeuCharFramework/NcfPackageSources into Developer-MAF-V3-Spark

    Modified by: Senparc - 20261103
    Change description: v0.24.16 add comprehensive tests for MCP endpoint management and background tenant scope

    Modified by: Senparc - 20261119
    Change description: v0.25.1 Localized Weixin account and administration surfaces

    Modified by: Senparc - 20261127
    Change description: v0.25.1.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.WeixinClaw;

public enum WeixinClawMediaKind
{
    Image = 1,
    File = 3,
    Voice = 4
}

public sealed class WeixinClawMediaService
{
    private readonly WeixinClawAccountService _accountService;
    private readonly WeixinClawMessageRecordService _recordService;
    private readonly WeixinClawApi _api;
    private readonly WeixinClawMediaStorageService _storage;
    private readonly WeixinClawFileManagerBridge _fileManagerBridge;

    /// <summary>
    /// Initializes inbound/outbound media download, storage, record, API, and FileManager dependencies.
    /// </summary>
    /// <param name="accountService">Weixin account and token service.</param>
    /// <param name="recordService">Inbound message record service.</param>
    /// <param name="api">Weixin Claw protocol client.</param>
    /// <param name="storage">Local media storage service.</param>
    /// <param name="fileManagerBridge">Optional FileManager import bridge.</param>
    public WeixinClawMediaService(
        WeixinClawAccountService accountService,
        WeixinClawMessageRecordService recordService,
        WeixinClawApi api,
        WeixinClawMediaStorageService storage,
        WeixinClawFileManagerBridge fileManagerBridge)
    {
        _accountService = accountService;
        _recordService = recordService;
        _api = api;
        _storage = storage;
        _fileManagerBridge = fileManagerBridge;
    }

    /// <summary>
    /// Downloads media items from an inbound message, stores them locally, and attempts FileManager import.
    /// Individual media failures are recorded on the item while allowing other items to continue.
    /// </summary>
    /// <param name="tenantId">The tenant receiving the media.</param>
    /// <param name="accountId">The Weixin account identifier.</param>
    /// <param name="identity">The message identity used for storage naming.</param>
    /// <param name="items">Inbound message items to inspect.</param>
    /// <param name="cancellationToken">Token used to cancel downloads.</param>
    /// <returns>Stored media results including errors for failed items.</returns>
    public async Task<List<WeixinClawStoredMedia>> DownloadInboundAsync(
        int tenantId,
        int accountId,
        string identity,
        IReadOnlyList<WeixinClawMessageItem> items,
        CancellationToken cancellationToken = default)
    {
        var storedItems = new List<WeixinClawStoredMedia>();
        var index = 0;
        foreach (var item in items ?? Array.Empty<WeixinClawMessageItem>())
        {
            var media = GetInboundMedia(item, out var kind, out var name);
            if (media == null)
            {
                continue;
            }

            var displayName = string.IsNullOrWhiteSpace(name)
                ? DefaultFileName(kind, item)
                : Path.GetFileName(name);
            var stored = new WeixinClawStoredMedia
            {
                Kind = kind,
                Name = displayName,
                ContentType = GuessContentType(kind, displayName, null),
                Size = 0
            };
            try
            {
                var bytes = await _api.DownloadMediaAsync(media, cancellationToken).ConfigureAwait(false);
                stored.Size = bytes.LongLength;
                stored.ContentType = GuessContentType(kind, displayName, bytes);
                stored.StorageKey = await _storage.SaveAsync(
                    accountId,
                    identity,
                    index,
                    displayName,
                    bytes,
                    cancellationToken).ConfigureAwait(false);
                await _fileManagerBridge.ImportAsync(
                    tenantId,
                    accountId,
                    identity,
                    stored,
                    bytes,
                    cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                stored.Error = ex.Message;
            }

            storedItems.Add(stored);
            index++;
        }

        return storedItems;
    }

    /// <summary>
    /// Encrypts, uploads, and sends outbound image, file, or voice media to a Weixin conversation.
    /// </summary>
    /// <param name="accountId">The connected Weixin account identifier.</param>
    /// <param name="fileName">The display/file name.</param>
    /// <param name="contentType">The source content type.</param>
    /// <param name="bytes">The plaintext media bytes, limited to 50 MiB.</param>
    /// <param name="kind">The protocol media kind.</param>
    /// <param name="toUserId">Optional destination user; recent conversation is used when absent.</param>
    /// <param name="replyToRecordId">Optional inbound record to reply to.</param>
    /// <param name="cancellationToken">Token used to cancel upload or send.</param>
    /// <returns>The outbound send result.</returns>
    /// <exception cref="ArgumentException">Thrown when media content is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="kind"/> is unsupported.</exception>
    /// <exception cref="InvalidOperationException">Thrown when account, session, upload, or media limits are invalid.</exception>
    public async Task<WeixinClawSendTextResult> SendAsync(
        int accountId,
        string fileName,
        string contentType,
        byte[] bytes,
        WeixinClawMediaKind kind,
        string toUserId = null,
        int? replyToRecordId = null,
        CancellationToken cancellationToken = default)
    {
        if (bytes == null || bytes.Length == 0)
        {
            throw new ArgumentException("媒体内容不能为空。", nameof(bytes));
        }
        if (bytes.Length > 50 * 1024 * 1024)
        {
            throw new InvalidOperationException("媒体文件不能超过 50 MB。");
        }
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), "不支持的微信媒体类型。");
        }
        var displayName = string.IsNullOrWhiteSpace(fileName) ? "微信媒体" : Path.GetFileName(fileName);
        var voiceEncodeType = kind == WeixinClawMediaKind.Voice
            ? GetVoiceEncodeType(displayName, contentType)
            : 0;

        var account = await _accountService.GetObjectAsync(item => item.Id == accountId)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("个人微信账号不存在或已删除。");
        var botToken = _accountService.UnprotectToken(account);
        if (string.IsNullOrWhiteSpace(botToken))
        {
            throw new InvalidOperationException("个人微信账号未连接或 token 无法解密。");
        }

        var replyRecord = replyToRecordId.HasValue
            ? await _recordService.GetInboundRecordAsync(accountId, replyToRecordId.Value).ConfigureAwait(false)
            : null;
        if (replyToRecordId.HasValue && replyRecord == null)
        {
            throw new InvalidOperationException("指定的入站消息不存在或不属于当前账号。");
        }
        var targetUserId = replyRecord?.FromUserId
            ?? (string.IsNullOrWhiteSpace(toUserId)
                ? account.LastMessageFromUserId ?? account.IlinkUserId
                : toUserId.Trim());
        var contextToken = replyRecord == null
            ? (string.Equals(targetUserId, account.LastMessageFromUserId, StringComparison.Ordinal)
                ? _accountService.UnprotectContextToken(account)
                : null)
            : _accountService.UnprotectContextToken(replyRecord.ContextTokenProtected);
        if (string.IsNullOrWhiteSpace(targetUserId) || string.IsNullOrWhiteSpace(contextToken))
        {
            throw new InvalidOperationException("没有可用的最近微信会话。请先让手机向微信 ClawBot 发送一条消息。");
        }

        var plainMd5 = Convert.ToHexString(MD5.HashData(bytes)).ToLowerInvariant();
        var aesKey = RandomNumberGenerator.GetBytes(16);
        var aesKeyHex = Convert.ToHexString(aesKey).ToLowerInvariant();
        var encrypted = EncryptAesEcb(bytes, aesKey);
        var fileKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
        var uploadResponse = await _api.GetUploadUrlAsync(
            account.BaseUrl,
            botToken,
            new WeixinClawGetUploadUrlRequest
            {
                FileKey = fileKey,
                MediaType = (int)kind,
                ToUserId = targetUserId,
                RawSize = bytes.Length,
                RawFileMd5 = plainMd5,
                FileSize = encrypted.Length,
                NoNeedThumb = true,
                AesKey = aesKeyHex
            },
            cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(uploadResponse.UploadFullUrl)
            && string.IsNullOrWhiteSpace(uploadResponse.UploadParam))
        {
            throw new InvalidOperationException("getuploadurl 没有返回 upload_full_url 或 upload_param。");
        }

        var encryptedQueryParam = await _api.UploadMediaAsync(
            uploadResponse.UploadFullUrl,
            uploadResponse.UploadParam,
            fileKey,
            encrypted,
            cancellationToken).ConfigureAwait(false);
        var media = new WeixinClawCdnMedia
        {
            EncryptQueryParam = encryptedQueryParam,
            // Official plugin sends the base64 representation of the hex AES key.
            AesKey = Convert.ToBase64String(Encoding.ASCII.GetBytes(aesKeyHex)),
            EncryptType = 1
        };

        var item = new WeixinClawMessageItem { Type = (int)GetMessageItemType(kind) };
        switch (kind)
        {
            case WeixinClawMediaKind.Image:
                item.ImageItem = new WeixinClawImageItem
                {
                    Media = media,
                    MidSize = encrypted.Length
                };
                break;
            case WeixinClawMediaKind.Voice:
                item.VoiceItem = new WeixinClawVoiceItem
                {
                    Media = media,
                    EncodeType = voiceEncodeType
                };
                break;
            default:
                item.FileItem = new WeixinClawFileItem
                {
                    Media = media,
                    FileName = displayName,
                    Len = bytes.Length.ToString(CultureInfo.InvariantCulture)
                };
                break;
        }

        var message = new WeixinClawMessage
        {
            ToUserId = targetUserId,
            ClientId = Guid.NewGuid().ToString("N"),
            MessageType = 2,
            MessageState = 2,
            ContextToken = contextToken,
            RunId = replyRecord?.RunId,
            ItemList = [item]
        };
        var record = await _recordService.AddOutboundPendingAsync(
            accountId,
            message.ClientId,
            account.IlinkUserId,
            targetUserId,
            message.MessageType,
            message.MessageState,
            $"[{kind}] {displayName}").ConfigureAwait(false);
        try
        {
            var storedMedia = new WeixinClawStoredMedia
            {
                Kind = kind.ToString().ToLowerInvariant(),
                Name = displayName,
                ContentType = GuessContentType(kind.ToString(), displayName, bytes),
                Size = bytes.LongLength,
                StorageKey = await _storage.SaveAsync(
                    accountId,
                    record.Id.ToString(),
                    0,
                    displayName,
                    bytes,
                    cancellationToken).ConfigureAwait(false)
            };
            record.SetText(WeixinClawMessageContent.Serialize(null, [storedMedia]));
            await _recordService.SaveObjectAsync(record).ConfigureAwait(false);

            var response = await _api.SendMessageAsync(
                account.BaseUrl,
                botToken,
                message,
                cancellationToken).ConfigureAwait(false);
            await _recordService.MarkSentAsync(record.Id, response.MessageId).ConfigureAwait(false);
            return new WeixinClawSendTextResult(record.Id, response.MessageId, targetUserId, true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await _recordService.MarkFailedAsync(record.Id, ex.Message).ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>
    /// Extracts inbound CDN media and derives the logical media kind and optional file name.
    /// </summary>
    /// <param name="item">The inbound message item.</param>
    /// <param name="kind">Receives the logical media kind.</param>
    /// <param name="name">Receives the source file name when supplied.</param>
    /// <returns>The CDN media payload, or <see langword="null"/> when the item has no supported media.</returns>
    private static WeixinClawCdnMedia GetInboundMedia(
        WeixinClawMessageItem item,
        out string kind,
        out string name)
    {
        kind = null;
        name = null;
        if (item == null)
        {
            return null;
        }

        switch (item.Type)
        {
            case 2 when item.ImageItem?.Media != null:
                kind = "image";
                return item.ImageItem.Media;
            case 3 when item.VoiceItem?.Media != null:
                kind = "voice";
                return item.VoiceItem.Media;
            case 4 when item.FileItem?.Media != null:
                kind = "file";
                name = item.FileItem.FileName;
                return item.FileItem.Media;
            case 5 when item.VideoItem?.Media != null:
                kind = "video";
                return item.VideoItem.Media;
            default:
                return null;
        }
    }

    /// <summary>
    /// Chooses a safe default file name for an inbound media kind.
    /// </summary>
    /// <param name="kind">The logical media kind.</param>
    /// <param name="item">The inbound item used to distinguish SILK voice.</param>
    /// <returns>The default display file name.</returns>
    private static string DefaultFileName(string kind, WeixinClawMessageItem item)
    {
        return kind switch
        {
            "image" => "微信图片.jpg",
            "voice" => item?.VoiceItem?.EncodeType == 6 ? "微信语音.silk" : "微信语音.bin",
            "video" => "微信视频.mp4",
            _ => "微信文件.bin"
        };
    }

    /// <summary>
    /// Detects the content type from media kind, file name, and leading bytes.
    /// </summary>
    /// <param name="kind">The logical media kind.</param>
    /// <param name="fileName">The file name hint.</param>
    /// <param name="bytes">The file bytes.</param>
    /// <returns>The detected MIME type.</returns>
    private static string GuessContentType(string kind, string fileName, byte[] bytes)
        => WeixinClawMediaFormat.GetContentType(kind, fileName, bytes);

    /// <summary>
    /// Encrypts media bytes using AES ECB with PKCS7 padding for the protocol payload.
    /// </summary>
    /// <param name="plain">The plaintext media bytes.</param>
    /// <param name="key">The protocol AES key.</param>
    /// <returns>The encrypted bytes.</returns>
    private static byte[] EncryptAesEcb(byte[] plain, byte[] key)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.PKCS7;
        using var encryptor = aes.CreateEncryptor();
        return encryptor.TransformFinalBlock(plain, 0, plain.Length);
    }

    /// <summary>
    /// Maps a supported voice file extension or MIME type to the protocol encoding code.
    /// </summary>
    /// <param name="fileName">The voice file name.</param>
    /// <param name="contentType">The voice MIME type.</param>
    /// <returns>The protocol voice encoding code.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the voice format is unsupported.</exception>
    private static int GetVoiceEncodeType(string fileName, string contentType)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension == ".silk") return 6;
        if (extension == ".mp3") return 7;
        var mimeType = contentType?.Split(';')[0].Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(extension))
        {
            if (mimeType is "audio/silk" or "audio/x-silk") return 6;
            if (mimeType is "audio/mpeg" or "audio/mp3") return 7;
        }
        throw new InvalidOperationException(
            "语音消息仅支持 SILK 或 MP3；其他音频格式请使用文件发送，不能标记为 OGG-Speex。");
    }

    /// <summary>
    /// Maps a media kind to the protocol message-item type.
    /// </summary>
    /// <param name="kind">The application media kind.</param>
    /// <returns>The protocol item type.</returns>
    private static WeixinClawMessageItemType GetMessageItemType(WeixinClawMediaKind kind) =>
        kind switch
        {
            WeixinClawMediaKind.Image => WeixinClawMessageItemType.Image,
            WeixinClawMediaKind.Voice => WeixinClawMessageItemType.Voice,
            _ => WeixinClawMessageItemType.File
        };
}

public enum WeixinClawMessageItemType
{
    Image = 2,
    Voice = 3,
    File = 4
}
