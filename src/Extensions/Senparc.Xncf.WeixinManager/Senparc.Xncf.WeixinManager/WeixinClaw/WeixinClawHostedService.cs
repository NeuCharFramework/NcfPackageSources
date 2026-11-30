/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinClawHostedService.cs
    File description: WeixinClawHostedService.cs implementation and project behavior.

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
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.WeixinClaw;

public sealed class WeixinClawHostedService : IHostedService, IDisposable
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IBackgroundTenantScopeFactory _tenantScopeFactory;
    private readonly WeixinClawHostedServiceOptions _options;
    private readonly ILogger<WeixinClawHostedService> _logger;
    private readonly ConcurrentDictionary<(int TenantId, int AccountId), RunningAccount> _runningAccounts = new();
    private readonly CancellationTokenSource _stoppingCts = new();
    private Task _runningTask;

    /// <summary>
    /// Initializes the tenant-aware Weixin Claw long-polling hosted service.
    /// </summary>
    /// <param name="scopeFactory">Factory for account-scoped services.</param>
    /// <param name="tenantScopeFactory">Factory for enabled-tenant scopes.</param>
    /// <param name="options">Polling and shutdown timing options.</param>
    /// <param name="logger">Hosted-service logger.</param>
    public WeixinClawHostedService(
        IServiceScopeFactory scopeFactory,
        IBackgroundTenantScopeFactory tenantScopeFactory,
        IOptions<WeixinClawHostedServiceOptions> options,
        ILogger<WeixinClawHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _tenantScopeFactory = tenantScopeFactory;
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger;
    }

    /// <summary>
    /// Starts the periodic account discovery and long-polling loop.
    /// </summary>
    /// <param name="cancellationToken">Hosted-service startup cancellation token.</param>
    /// <returns>A completed task after loop scheduling.</returns>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _runningTask = Task.Run(() => RunAsync(_stoppingCts.Token), CancellationToken.None);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Cancels account loops and waits within the configured shutdown window.
    /// </summary>
    /// <param name="cancellationToken">Token controlling the shutdown wait.</param>
    /// <returns>A task that completes after stop requests and account waits.</returns>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _stoppingCts.Cancel();
        if (_runningTask == null)
        {
            return;
        }

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(_options.GetShutdownWait());
        try
        {
            await _runningTask.WaitAsync(timeoutCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("个人微信 Claw 长轮询已发出停止信号，主站继续退出。");
        }

        var accountTasks = _runningAccounts.Values
            .Select(z => z.Task)
            .Where(task => task != null && !task.IsCompleted)
            .ToArray();
        if (accountTasks.Length == 0)
        {
            return;
        }

        try
        {
            await Task.WhenAll(accountTasks).WaitAsync(timeoutCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation(
                "个人微信 Claw 账号任务未在停止等待窗口内全部结束，主站继续退出：Count={Count}",
                accountTasks.Length);
        }
    }

    /// <summary>
    /// Runs the periodic tenant/account scan until cancellation and isolates per-scan failures
    /// so one failed account discovery does not terminate the hosted service.
    /// </summary>
    /// <param name="stoppingToken">Token that ends the background loop.</param>
    private async Task RunAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var timer = new PeriodicTimer(_options.GetScanInterval());
            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
            {
                try
                {
                    await ScanAccountsAsync(stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "扫描个人微信 Claw 账号失败。");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    /// <summary>
    /// Disposes the hosted-service cancellation source.
    /// </summary>
    public void Dispose()
    {
        _stoppingCts.Dispose();
    }

    /// <summary>
    /// Discovers enabled polling accounts across tenants and starts missing account loops.
    /// Stale running-account loops are canceled after the scan.
    /// </summary>
    /// <param name="stoppingToken">The hosted-service cancellation token.</param>
    private async Task ScanAccountsAsync(CancellationToken stoppingToken)
    {
        var accounts = new List<(int TenantId, int AccountId)>();
        await _tenantScopeFactory.ForEachEnabledTenantAsync(async (services, cancellationToken) =>
        {
            var accountService = services.GetRequiredService<WeixinClawAccountService>();
            accounts.AddRange(await accountService.GetPollingAccountsAsync(cancellationToken).ConfigureAwait(false));
        }, stoppingToken).ConfigureAwait(false);

        var activeKeys = new HashSet<(int TenantId, int AccountId)>();
        var startedCount = 0;
        foreach (var account in accounts)
        {
            var key = (account.TenantId, account.AccountId);
            activeKeys.Add(key);
            if (_runningAccounts.ContainsKey(key))
            {
                continue;
            }

            var accountState = new RunningAccount(stoppingToken);
            if (_runningAccounts.TryAdd(key, accountState))
            {
                startedCount++;
                accountState.Task = RunAccountAndCleanupAsync(key, accountState);
            }
            else
            {
                accountState.Dispose();
            }
        }

        var canceledCount = CancelStaleAccounts(activeKeys);
        _logger.LogDebug(
            "个人微信 Claw 扫描完成：Discovered={DiscoveredCount}, Active={ActiveCount}, Started={StartedCount}, Canceled={CanceledCount}",
            accounts.Count,
            _runningAccounts.Count,
            startedCount,
            canceledCount);
    }

    /// <summary>
    /// Runs one account loop and removes/disposes its state when the loop exits.
    /// </summary>
    /// <param name="key">The tenant/account key.</param>
    /// <param name="state">The running-account cancellation state.</param>
    private async Task RunAccountAndCleanupAsync((int TenantId, int AccountId) key, RunningAccount state)
    {
        try
        {
            await RunAccountAsync(key.TenantId, key.AccountId, state.Token).ConfigureAwait(false);
        }
        finally
        {
            _runningAccounts.TryRemove(new KeyValuePair<(int TenantId, int AccountId), RunningAccount>(key, state));
            state.Dispose();
        }
    }

    /// <summary>
    /// Polls one WeixinClaw account, processes inbound messages, and handles reconnect/backoff behavior.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <param name="accountId">The WeixinClaw account identifier.</param>
    /// <param name="stoppingToken">The account-loop cancellation token.</param>
    private async Task RunAccountAsync(
        int tenantId,
        int accountId,
        CancellationToken stoppingToken)
    {
        string baseUrl = null;
        string token = null;
        var notifiedStart = false;
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                using var scope = await _tenantScopeFactory.TryCreateScopeAsync(tenantId, stoppingToken).ConfigureAwait(false);
                if (scope == null)
                {
                    return;
                }
                var accountService = scope.ServiceProvider.GetRequiredService<WeixinClawAccountService>();
                var account = await accountService.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
                if (account == null || !account.Enabled)
                {
                    return;
                }

                baseUrl = account.BaseUrl;
                token = accountService.UnprotectToken(account);
                if (string.IsNullOrWhiteSpace(token))
                {
                    account.MarkError("bot token 无法解密，请重新扫码连接。");
                    await accountService.SaveObjectAsync(account).ConfigureAwait(false);
                    return;
                }

                var api = scope.ServiceProvider.GetRequiredService<WeixinClawApi>();
                if (!notifiedStart)
                {
                    try
                    {
                        await api.NotifyStartAsync(baseUrl, token, stoppingToken).ConfigureAwait(false);
                        notifiedStart = true;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug(ex, "通知个人微信 Claw 启动失败，继续尝试拉取消息。");
                    }
                }
                WeixinClawGetUpdatesResponse response;
                try
                {
                    response = await api.GetUpdatesAsync(
                        baseUrl,
                        token,
                        account.GetUpdatesBuf,
                        stoppingToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (IsExpectedLongPollTimeout(ex, stoppingToken))
                {
                    //Legacy comment translated to English.
                    //Legacy comment translated to English.
                    _logger.LogDebug(
                        ex,
                        "个人微信 Claw 账号 {AccountId} 长轮询达到宿主超时边界，继续下一轮：{ExceptionType}",
                        account.Id,
                        ex.GetType().FullName);
                    account.MarkRunning();
                    await accountService.SaveObjectAsync(account).ConfigureAwait(false);
                    continue;
                }

                if (response.Ret != 0)
                {
                    account.MarkError($"{response.Errcode ?? response.Ret}: {response.Errmsg}");
                    await accountService.SaveObjectAsync(account).ConfigureAwait(false);
                    await Task.Delay(_options.GetErrorRetryDelay(), stoppingToken).ConfigureAwait(false);
                    continue;
                }

                var receiptService = scope.ServiceProvider.GetRequiredService<WeixinClawMessageReceiptService>();
                var recordService = scope.ServiceProvider.GetRequiredService<WeixinClawMessageRecordService>();
                var dispatcher = scope.ServiceProvider.GetRequiredService<WeixinClawMessageDispatcher>();
                var handledMessage = false;
                var mediaService = scope.ServiceProvider.GetRequiredService<WeixinClawMediaService>();
                foreach (var message in response.Msgs ?? Enumerable.Empty<WeixinClawMessage>())
                {
                    var hasMessageId = !string.IsNullOrWhiteSpace(message.MessageId);
                    var messageId = hasMessageId
                        ? message.MessageId
                        : "seq:" + message.Seq;
                    var receiptSeq = hasMessageId ? message.Seq : 0;
                    if (!await receiptService.TryCreateAsync(account.Id, messageId, receiptSeq).ConfigureAwait(false))
                    {
                        continue;
                    }

                    handledMessage = true;
                    _logger.LogInformation(
                        "个人微信 Claw 账号 {AccountId} 收到消息：MessageId={MessageId}, Seq={Seq}, MessageType={MessageType}, ItemCount={ItemCount}, HasContextToken={HasContextToken}",
                        account.Id,
                        messageId,
                        message.Seq,
                        message.MessageType,
                        message.ItemList?.Count ?? 0,
                        !string.IsNullOrWhiteSpace(message.ContextToken));

                    var text = string.Join(
                        Environment.NewLine,
                        (message.ItemList ?? new())
                            .Where(z => z.Type == 1 && !string.IsNullOrWhiteSpace(z.TextItem?.Text))
                            .Select(z => z.TextItem.Text));
                    var mediaItems = message.MessageType == 1
                        ? await mediaService.DownloadInboundAsync(
                            tenantId,
                            account.Id,
                            messageId,
                            message.ItemList,
                            stoppingToken).ConfigureAwait(false)
                        : new List<WeixinClawStoredMedia>();
                    if (message.MessageType == 1
                        && (!string.IsNullOrWhiteSpace(text) || mediaItems.Count > 0))
                    {
                        try
                        {
                            var protectedContextToken = accountService.ProtectContextToken(message.ContextToken);
                            account.MarkMessageReceived(
                                message.FromUserId,
                                protectedContextToken);
                            await accountService.SaveObjectAsync(account).ConfigureAwait(false);
                            await recordService.AddInboundAsync(
                                account.Id,
                                messageId,
                                message.Seq,
                                message.FromUserId,
                                message.ToUserId,
                                protectedContextToken,
                                message.RunId,
                                message.MessageType,
                                message.MessageState,
                                WeixinClawMessageContent.Serialize(text, mediaItems),
                                message.CreateTimeMs > 0
                                    ? DateTimeOffset.FromUnixTimeMilliseconds(message.CreateTimeMs).UtcDateTime
                                    : DateTime.UtcNow).ConfigureAwait(false);

                            await dispatcher.DispatchAsync(new WeixinClawMessageReceivedContext(
                                account.Id,
                                account.Name,
                                messageId,
                                message.Seq,
                                message.FromUserId,
                                message.ToUserId,
                                message.GroupId,
                                message.ContextToken,
                                message.RunId,
                                text,
                                message.CreateTimeMs > 0
                                    ? DateTimeOffset.FromUnixTimeMilliseconds(message.CreateTimeMs)
                                    : DateTimeOffset.UtcNow), stoppingToken).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(
                                ex,
                                "个人微信 Claw 账号 {AccountId} 分发消息 {MessageId} 失败。",
                                account.Id,
                                messageId);
                        }
                    }
                }

                if (response.GetUpdatesBuf != null)
                {
                    account.SetCursor(response.GetUpdatesBuf);
                }
                if (!handledMessage)
                {
                    account.MarkRunning();
                }
                await accountService.SaveObjectAsync(account).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "个人微信 Claw 账号 {AccountId} 长轮询失败。", accountId);
            try
            {
                using var scope = await _tenantScopeFactory.TryCreateScopeAsync(tenantId, stoppingToken).ConfigureAwait(false);
                if (scope != null)
                {
                    var accountService = scope.ServiceProvider.GetRequiredService<WeixinClawAccountService>();
                    var account = await accountService.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
                    if (account != null)
                    {
                        account.MarkError(ex.Message);
                        await accountService.SaveObjectAsync(account).ConfigureAwait(false);
                    }
                }
            }
            catch (Exception updateException)
            {
                _logger.LogDebug(updateException, "记录个人微信 Claw 错误状态失败。");
            }
        }
        finally
        {
            if (!stoppingToken.IsCancellationRequested
                && !string.IsNullOrWhiteSpace(baseUrl)
                && !string.IsNullOrWhiteSpace(token))
            {
                try
                {
                    using var notifyTimeout = new CancellationTokenSource(_options.GetNotifyStopTimeout());
                    using var scope = _scopeFactory.CreateScope();
                    var api = scope.ServiceProvider.GetRequiredService<WeixinClawApi>();
                    await api.NotifyStopAsync(baseUrl, token, notifyTimeout.Token).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "通知个人微信 Claw 停止失败。");
                }
            }
        }
    }

    /// <summary>
    /// Cancels running account loops that have completed or were not discovered in the latest scan.
    /// </summary>
    /// <param name="activeKeys">The account keys discovered by the latest scan.</param>
    /// <returns>The number of account states canceled.</returns>
    private int CancelStaleAccounts(HashSet<(int TenantId, int AccountId)> activeKeys)
    {
        var canceledCount = 0;
        foreach (var item in _runningAccounts)
        {
            if (item.Value.Task?.IsCompleted == true || !activeKeys.Contains(item.Key))
            {
                item.Value.Cancel();
                canceledCount++;
            }
        }

        return canceledCount;
    }

    /// <summary>
    /// Determines whether an exception is an expected long-poll timeout rather than a real failure.
    /// </summary>
    /// <param name="exception">The polling exception.</param>
    /// <param name="stoppingToken">The hosted-service cancellation token.</param>
    /// <returns><see langword="true"/> when the timeout may be ignored and polling resumed.</returns>
    private static bool IsExpectedLongPollTimeout(
        Exception exception,
        CancellationToken stoppingToken)
    {
        if (stoppingToken.IsCancellationRequested)
        {
            return false;
        }

        for (var current = exception; current != null; current = current.InnerException)
        {
            if (current is TaskCanceledException
                || string.Equals(
                    current.GetType().FullName,
                    "Polly.Timeout.TimeoutRejectedException",
                    StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private sealed class RunningAccount : IDisposable
    {
        private readonly object _sync = new();
        private readonly CancellationTokenSource _cancellationTokenSource;
        private readonly CancellationTokenRegistration _stoppingRegistration;
        private bool _disposeRequested;
        private int _cancelOperations;

        /// <summary>
        /// Creates a per-account cancellation state linked to the hosted-service stop token.
        /// </summary>
        /// <param name="stoppingToken">The host token that should cancel this account loop.</param>
        public RunningAccount(CancellationToken stoppingToken)
        {
            _cancellationTokenSource = new CancellationTokenSource();
            Token = _cancellationTokenSource.Token;
            _stoppingRegistration = stoppingToken.Register(Cancel);
        }

        public CancellationToken Token { get; }

        public Task Task { get; set; }

        /// <summary>
        /// Requests cancellation of the account loop and safely coordinates concurrent disposal.
        /// </summary>
        public void Cancel()
        {
            lock (_sync)
            {
                if (_disposeRequested)
                {
                    return;
                }
                _cancelOperations++;
            }

            try
            {
                _cancellationTokenSource.Cancel();
            }
            finally
            {
                lock (_sync)
                {
                    _cancelOperations--;
                    if (_disposeRequested && _cancelOperations == 0)
                    {
                        _cancellationTokenSource.Dispose();
                    }
                }
            }
        }

        /// <summary>
        /// Unregisters the host callback and disposes the account cancellation source.
        /// </summary>
        public void Dispose()
        {
            lock (_sync)
            {
                if (_disposeRequested)
                {
                    return;
                }
                _disposeRequested = true;
                if (_cancelOperations == 0)
                {
                    _cancellationTokenSource.Dispose();
                }
            }
            // Shutdown callbacks may be waiting to enter Cancel(), so unregister outside the lock.
            _stoppingRegistration.Dispose();
        }
    }
}
