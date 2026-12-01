/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinClawLoginService.cs
    File description: WeixinClawLoginService.cs implementation and project behavior.

    Created by: Senparc - 20260920

    Modified by: Senparc - 20261005
    Change description: v0.24.9 0.24.9 Merge branch 'Developer-MAF-V3-Spark' of https://github.com/NeuCharFramework/NcfPackageSources into Developer-MAF-V3-Spark

    Modified by: Senparc - 20261028
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.24.16 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.25.1 Localized Weixin account and administration surfaces

    Modified by: Senparc - 20261127
    Change description: v0.25.1.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.WeixinClaw;

public sealed class WeixinClawLoginService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ConcurrentDictionary<string, LoginSession> _sessions = new();

    /// <summary>
    /// Resolves a scoped protocol API instance for QR-code and login-status requests.
    /// </summary>
    /// <returns>A scoped API client; the scope is disposed after the client is returned.</returns>
    private WeixinClawApi CreateApi()
    {
        using var scope = _scopeFactory.CreateScope();
        return scope.ServiceProvider.GetRequiredService<WeixinClawApi>();
    }

    /// <summary>
    /// Initializes the QR login session service.
    /// </summary>
    /// <param name="scopeFactory">Factory used to persist the authenticated account.</param>
    public WeixinClawLoginService(
        IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    /// <summary>
    /// Starts a QR login session and returns rendered QR-code data.
    /// </summary>
    /// <param name="name">The account display name.</param>
    /// <param name="promptRangeCode">Optional PromptRange binding.</param>
    /// <param name="cancellationToken">Token used to cancel QR retrieval.</param>
    /// <returns>The new login session status.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the protocol returns an invalid QR response.</exception>
    public async Task<WeixinClawLoginStatus> StartAsync(
        string name,
        string promptRangeCode,
        CancellationToken cancellationToken = default)
    {
        foreach (var expired in _sessions.Where(z => DateTimeOffset.UtcNow - z.Value.StartedAt > TimeSpan.FromMinutes(10)).ToList())
        {
            _sessions.TryRemove(expired.Key, out _);
        }

        var qr = await CreateApi().GetQrCodeAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(qr.Qrcode) || string.IsNullOrWhiteSpace(qr.QrcodeImageContent))
        {
            throw new InvalidOperationException("微信 Claw 服务没有返回有效二维码。");
        }

        var sessionId = Guid.NewGuid().ToString("N");
        _sessions[sessionId] = new LoginSession
        {
            Id = sessionId,
            Name = string.IsNullOrWhiteSpace(name) ? "个人微信" : name.Trim(),
            PromptRangeCode = promptRangeCode?.Trim(),
            Qrcode = qr.Qrcode,
            QrcodeImageContent = WeixinClawQrCodeRenderer.RenderDataUri(qr.QrcodeImageContent),
            QrcodeUrl = qr.QrcodeImageContent,
            ApiBaseUrl = WeixinClawProtocol.DefaultBaseUrl,
            StartedAt = DateTimeOffset.UtcNow,
            Status = "wait"
        };
        return ToStatus(_sessions[sessionId]);
    }

    /// <summary>
    /// Polls a QR login session and persists the account when the protocol confirms login.
    /// </summary>
    /// <param name="sessionId">The local login session identifier.</param>
    /// <param name="verifyCode">Optional protocol verification code.</param>
    /// <param name="cancellationToken">Token used to cancel status polling.</param>
    /// <param name="tenant">Optional tenant snapshot restored before account persistence.</param>
    /// <returns>The current login status or an expired/invalid result.</returns>
    public async Task<WeixinClawLoginStatus> PollAsync(
        string sessionId,
        string verifyCode = null,
        CancellationToken cancellationToken = default,
        RequestTenantSnapshot? tenant = null)
    {
        if (!_sessions.TryGetValue(sessionId, out var session))
        {
            return new WeixinClawLoginStatus(sessionId, "expired", null, null, null, null, null, "登录会话不存在或已过期。", null);
        }
        if (DateTimeOffset.UtcNow - session.StartedAt > TimeSpan.FromMinutes(10))
        {
            session.Status = "expired";
            session.Error = "二维码已过期，请重新获取。";
            return CompleteSession(session);
        }
        if (session.Status == "confirmed")
        {
            return CompleteSession(session);
        }

        await session.PollLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (DateTimeOffset.UtcNow - session.StartedAt > TimeSpan.FromMinutes(10))
            {
                session.Status = "expired";
                session.Error = "二维码已过期，请重新获取。";
                return CompleteSession(session);
            }
            if (session.Status == "confirmed")
            {
                return CompleteSession(session);
            }

            var response = await CreateApi().GetQrCodeStatusAsync(
                session.Qrcode,
                verifyCode,
                baseUrl: session.ApiBaseUrl,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            session.Status = response.Status ?? "wait";

            if (string.Equals(response.Status, "scanned_but_redirect", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(response.RedirectHost))
            {
                session.ApiBaseUrl = response.RedirectHost.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                    ? response.RedirectHost
                    : "https://" + response.RedirectHost;
            }

            if (string.Equals(response.Status, "confirmed", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(response.BotToken) ||
                    string.IsNullOrWhiteSpace(response.IlinkBotId) ||
                    string.IsNullOrWhiteSpace(response.IlinkUserId))
                {
                    session.Status = "error";
                    session.Error = "登录成功响应缺少 bot token 或账号标识。";
                    return CompleteSession(session);
                }

                var effectiveBaseUrl = string.IsNullOrWhiteSpace(response.BaseUrl)
                    ? session.ApiBaseUrl
                    : response.BaseUrl;

                var account = new WeixinClawAccountDto
                {
                    Name = session.Name,
                    BaseUrl = effectiveBaseUrl,
                    BotToken = response.BotToken,
                    IlinkBotId = response.IlinkBotId,
                    IlinkUserId = response.IlinkUserId,
                    PromptRangeCode = session.PromptRangeCode,
                    Enabled = true
                };
                using var scope = _scopeFactory.CreateScope();
                tenant?.Restore(scope.ServiceProvider);
                var accountService = scope.ServiceProvider.GetRequiredService<WeixinClawAccountService>();
                var saved = await accountService.SaveSettingsAsync(account).ConfigureAwait(false);
                saved.SetAuthenticated(
                    accountService.ProtectToken(response.BotToken),
                    response.IlinkBotId,
                    response.IlinkUserId,
                    WeixinClawApi.NormalizeBaseUrl(effectiveBaseUrl));
                await accountService.SaveObjectAsync(saved).ConfigureAwait(false);

                session.Status = "confirmed";
                session.AccountId = saved.Id;
                session.AccountBotId = response.IlinkBotId;
                session.AccountUserId = response.IlinkUserId;
                session.Error = null;
                return CompleteSession(session);
            }
            else if (session.Status is "expired" or "verify_code_blocked" or "scanned_but_redirect" or "binded_redirect")
            {
                session.Error = "当前二维码状态：" + session.Status;
            }

            if (session.Status == "error")
            {
                return CompleteSession(session);
            }

            return ToStatus(session);
        }
        finally
        {
            session.PollLock.Release();
        }
    }

    /// <summary>
    /// Projects internal session state into the public login-status contract.
    /// </summary>
    /// <param name="session">The internal login session.</param>
    /// <returns>The status visible to the administration client.</returns>
    private static WeixinClawLoginStatus ToStatus(LoginSession session)
    {
        return new WeixinClawLoginStatus(
            session.Id,
            session.Status,
            session.QrcodeImageContent,
            session.AccountId,
            session.AccountBotId,
            session.AccountUserId,
            session.StartedAt,
            session.Error,
            session.QrcodeUrl);
    }

    /// <summary>
    /// Projects and removes a terminal login session from the in-memory store.
    /// </summary>
    /// <param name="session">The terminal session.</param>
    /// <returns>The final login status.</returns>
    private WeixinClawLoginStatus CompleteSession(LoginSession session)
    {
        var status = ToStatus(session);
        _sessions.TryRemove(session.Id, out _);
        return status;
    }

    private sealed class LoginSession
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string PromptRangeCode { get; set; }
        public string Qrcode { get; set; }
        public string QrcodeImageContent { get; set; }
        public string QrcodeUrl { get; set; }
        public string ApiBaseUrl { get; set; }
        public DateTimeOffset StartedAt { get; set; }
        public string Status { get; set; }
        public string Error { get; set; }
        public int? AccountId { get; set; }
        public string AccountBotId { get; set; }
        public string AccountUserId { get; set; }
        public SemaphoreSlim PollLock { get; } = new(1, 1);
    }
}

public sealed record WeixinClawLoginStatus(
    string SessionId,
    string Status,
    string QrcodeImageContent,
    int? AccountId,
    string AccountBotId,
    string AccountUserId,
    DateTimeOffset? StartedAt,
    string Error,
    string QrcodeUrl);
