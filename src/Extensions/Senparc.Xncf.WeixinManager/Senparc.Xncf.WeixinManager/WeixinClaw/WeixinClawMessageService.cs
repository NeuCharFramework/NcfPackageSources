/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinClawMessageService.cs
    File description: WeixinClawMessageService.cs implementation and project behavior.

    Created by: Senparc - 20260920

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

using Microsoft.Extensions.Logging;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.WeixinClaw;

public sealed class WeixinClawMessageService : IWeixinClawMessageSender
{
    private readonly WeixinClawAccountService _accountService;
    private readonly WeixinClawMessageRecordService _recordService;
    private readonly WeixinClawApi _api;
    private readonly ILogger<WeixinClawMessageService> _logger;

    /// <summary>
    /// Initializes the text-message sender with account, record, protocol, and logging services.
    /// </summary>
    /// <param name="accountService">The account service used to resolve and unprotect credentials.</param>
    /// <param name="recordService">The record service used for reply context and persistence.</param>
    /// <param name="api">The protocol API client.</param>
    /// <param name="logger">The sender logger.</param>
    public WeixinClawMessageService(
        WeixinClawAccountService accountService,
        WeixinClawMessageRecordService recordService,
        WeixinClawApi api,
        ILogger<WeixinClawMessageService> logger)
    {
        _accountService = accountService;
        _recordService = recordService;
        _api = api;
        _logger = logger;
    }

    /// <summary>
    /// Sends text through an account and discards the detailed send result.
    /// </summary>
    /// <param name="accountId">The account identifier.</param>
    /// <param name="toUserId">The recipient, or blank to use the latest inbound user.</param>
    /// <param name="text">The non-empty message text.</param>
    /// <param name="contextToken">Optional conversation context token.</param>
    /// <param name="runId">Optional workflow run identifier.</param>
    /// <param name="cancellationToken">Token used to cancel sending.</param>
    public async Task SendTextAsync(
        int accountId,
        string toUserId,
        string text,
        string contextToken = null,
        string runId = null,
        CancellationToken cancellationToken = default)
    {
        await SendTextWithResultAsync(
            accountId,
            toUserId,
            text,
            contextToken,
            runId: runId,
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Sends text, optionally linked to an inbound record, and persists the outbound record.
    /// </summary>
    /// <param name="accountId">The account identifier.</param>
    /// <param name="toUserId">The recipient, or blank to use the latest inbound user.</param>
    /// <param name="text">The non-empty message text.</param>
    /// <param name="contextToken">Optional conversation context token.</param>
    /// <param name="replyToRecordId">Optional inbound record used to derive recipient/context.</param>
    /// <param name="runId">Optional workflow run identifier.</param>
    /// <param name="cancellationToken">Token used to cancel sending.</param>
    /// <returns>Identifiers and target information for the persisted outbound message.</returns>
    /// <exception cref="ArgumentException">Thrown when text or recipient data is unavailable.</exception>
    /// <exception cref="InvalidOperationException">Thrown when account/token/reply-record state is invalid.</exception>
    public async Task<WeixinClawSendTextResult> SendTextWithResultAsync(
        int accountId,
        string toUserId,
        string text,
        string contextToken = null,
        int? replyToRecordId = null,
        string runId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("text is required.", nameof(text));
        }

        var account = await _accountService.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
        if (account == null)
        {
            throw new InvalidOperationException($"个人微信账号不存在或已删除：{accountId}");
        }

        var token = _accountService.UnprotectToken(account);
        if (string.IsNullOrWhiteSpace(token))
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
        if (string.IsNullOrWhiteSpace(targetUserId))
        {
            throw new ArgumentException(
                "toUserId 不能为空，且当前账号没有可用的最近入站用户。",
                nameof(toUserId));
        }

        var effectiveContextToken = contextToken;
        runId = replyRecord?.RunId ?? runId;
        if (replyRecord != null)
        {
            effectiveContextToken = _accountService.UnprotectContextToken(
                replyRecord.ContextTokenProtected);
        }
        if (string.IsNullOrWhiteSpace(effectiveContextToken)
            && string.Equals(
                targetUserId,
                account.LastMessageFromUserId,
                StringComparison.Ordinal))
        {
            effectiveContextToken = _accountService.UnprotectContextToken(account);
        }
        var contextTokenUsed = !string.IsNullOrWhiteSpace(effectiveContextToken);
        if (string.IsNullOrWhiteSpace(effectiveContextToken))
        {
            throw new InvalidOperationException(
                "当前没有可用的微信会话上下文。请先在手机端向“微信 ClawBot”发送一条文字消息，再发送回复。");
        }

        var message = new WeixinClawMessage
        {
            ToUserId = targetUserId,
            ClientId = Guid.NewGuid().ToString("N"),
            MessageType = 2,
            MessageState = 2,
            ContextToken = effectiveContextToken,
            RunId = runId,
            ItemList =
            [
                new WeixinClawMessageItem
                {
                    Type = 1,
                    TextItem = new WeixinClawTextItem { Text = text }
                }
            ]
        };

        var record = await _recordService.AddOutboundPendingAsync(
            accountId,
            message.ClientId,
            account.IlinkUserId,
            targetUserId,
            message.MessageType,
            message.MessageState,
            text).ConfigureAwait(false);
        try
        {
            var result = await _api.SendMessageAsync(
                account.BaseUrl,
                token,
                message,
                cancellationToken).ConfigureAwait(false);
            _logger.LogInformation(
                "个人微信 Claw 出站文字请求已返回：AccountId={AccountId}, TargetUserId={TargetUserId}, Ret={Ret}, MessageIdPresent={MessageIdPresent}, ContextTokenUsed={ContextTokenUsed}, RunIdPresent={RunIdPresent}",
                accountId,
                targetUserId,
                result.Ret,
                !string.IsNullOrWhiteSpace(result.MessageId),
                contextTokenUsed,
                !string.IsNullOrWhiteSpace(runId));
            await _recordService.MarkSentAsync(record.Id, result.MessageId).ConfigureAwait(false);
            return new WeixinClawSendTextResult(
                record.Id,
                result.MessageId,
                targetUserId,
                contextTokenUsed);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await _recordService.MarkFailedAsync(record.Id, ex.Message).ConfigureAwait(false);
            throw;
        }
    }
}

public sealed record WeixinClawSendTextResult(
    int RecordId,
    string MessageId,
    string TargetUserId,
    bool ContextTokenUsed);
