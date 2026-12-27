/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WorkBuddyRunService.cs
    File description: Senparc.Xncf.WorkBuddy.Domain.Services related implementation

    Created by: Senparc - 20261209

    Modified by: Senparc - 20261227
    Change description: v0.1.1-preview.11 Extend WorkBuddy integration and administration capabilities.

----------------------------------------------------------------*/

using System.Collections.Concurrent;
using System.Text.Json;
using Senparc.AI.WorkBuddy;

namespace Senparc.Xncf.WorkBuddy.Domain.Services;

public sealed class WorkBuddyConnectionOptions
{
    public string BaseAddress { get; init; } = "http://127.0.0.1:8080";
    public string ApiPrefix { get; init; } = "/api/v1";
    public string? BearerToken { get; init; }
    public int TimeoutSeconds { get; init; } = 60;

    public WorkBuddyClientOptions ToClientOptions() => new()
    {
        BaseAddress = BaseAddress,
        ApiPrefix = ApiPrefix,
        BearerToken = BearerToken,
        Timeout = TimeSpan.FromSeconds(Math.Clamp(TimeoutSeconds, 5, 600))
    };

    public static WorkBuddyConnectionOptions From(IReadOnlyDictionary<string, string> values)
    {
        var timeout = values.TryGetValue("timeoutSeconds", out var timeoutValue)
                      && int.TryParse(timeoutValue, out var parsed)
            ? parsed
            : 60;
        return new WorkBuddyConnectionOptions
        {
            BaseAddress = Get(values, "baseAddress", "http://127.0.0.1:8080"),
            ApiPrefix = Get(values, "apiPrefix", "/api/v1"),
            BearerToken = values.TryGetValue("bearerToken", out var token) ? token : null,
            TimeoutSeconds = timeout
        };
    }

    private static string Get(IReadOnlyDictionary<string, string> values, string key, string fallback)
        => values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : fallback;
}

public sealed class WorkBuddyRunSnapshot
{
    public required string Id { get; init; }
    public int OwnerId { get; init; }
    public string? RemoteRunId { get; init; }
    public string Prompt { get; init; } = string.Empty;
    public WorkBuddyRunStatus Status { get; init; }
    public string? SessionId { get; init; }
    public string? Output { get; init; }
    public string? Error { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; init; }
    public IReadOnlyList<WorkBuddyRunEvent> Events { get; init; } = [];
}

public sealed class WorkBuddyRunService
{
    private readonly ConcurrentDictionary<string, WorkBuddyRunRecord> _runs = new(StringComparer.Ordinal);

    public async Task<WorkBuddyRunSnapshot> StartAsync(
        WorkBuddyConnectionOptions options,
        WorkBuddyRunRequest request,
        int ownerId = 0,
        CancellationToken cancellationToken = default)
    {
        var client = CreateClient(options);
        try
        {
            var remote = await client.StartRunAsync(request, cancellationToken).ConfigureAwait(false);
            var record = new WorkBuddyRunRecord(
                Guid.NewGuid().ToString("N"),
                ownerId,
                remote.Id,
                request.Prompt,
                request.SessionId,
                options,
                remote.Status,
                remote.Output,
                remote.Error);
            _runs[record.Id] = record;
            _ = ConsumeAsync(record, client);
            return record.Snapshot();
        }
        catch
        {
            DisposeClient(client);
            throw;
        }
    }

    public async Task<WorkBuddyRunSnapshot?> GetAsync(
        string id,
        int ownerId = 0,
        CancellationToken cancellationToken = default)
    {
        if (_runs.TryGetValue(id, out var record)
            && (ownerId <= 0 || record.OwnerId <= 0 || record.OwnerId == ownerId))
        {
            return record.Snapshot();
        }

        return null;
    }

    public async Task<bool> CancelAsync(
        string id,
        int ownerId = 0,
        CancellationToken cancellationToken = default)
    {
        if (!_runs.TryGetValue(id, out var record)
            || (ownerId > 0 && record.OwnerId > 0 && record.OwnerId != ownerId)
            || string.IsNullOrWhiteSpace(record.RemoteRunId))
        {
            return false;
        }

        var client = CreateClient(record.Options);
        try
        {
            var cancelled = await client.CancelRunAsync(record.RemoteRunId, cancellationToken).ConfigureAwait(false);
            if (cancelled)
            {
                record.SetStatus(WorkBuddyRunStatus.Cancelled, "Cancelled by NCF.");
            }

            return cancelled;
        }
        finally
        {
            DisposeClient(client);
        }
    }

    public async Task<IReadOnlyList<WorkBuddySessionInfo>> ListSessionsAsync(
        WorkBuddyConnectionOptions options,
        CancellationToken cancellationToken = default)
    {
        var client = CreateClient(options);
        try
        {
            return await client.ListSessionsAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            DisposeClient(client);
        }
    }

    public async Task<WorkBuddyCapabilities> TestAsync(
        WorkBuddyConnectionOptions options,
        CancellationToken cancellationToken = default)
    {
        var client = CreateClient(options);
        try
        {
            return await client.GetCapabilitiesAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            DisposeClient(client);
        }
    }

    private IWorkBuddyClient CreateClient(WorkBuddyConnectionOptions options)
        => WorkBuddyClientFactory.Create(options.ToClientOptions());

    private async Task ConsumeAsync(WorkBuddyRunRecord record, IWorkBuddyClient client)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(record.RemoteRunId))
            {
                record.SetStatus(WorkBuddyRunStatus.Failed, "CodeBuddy Code returned an empty run ID.");
                return;
            }

            await foreach (var item in client.StreamRunAsync(record.RemoteRunId))
            {
                record.AddEvent(item);
                if (item.IsTerminal)
                {
                    record.SetStatus(
                        item.Status,
                        item.Error ?? item.Text ?? item.Status.ToString());
                }
            }

            if (!record.IsTerminal)
            {
                record.SetStatus(WorkBuddyRunStatus.Completed, record.Output ?? "CodeBuddy Code stream ended.");
            }
        }
        catch (Exception exception)
        {
            record.SetStatus(WorkBuddyRunStatus.Failed, exception.Message);
        }
        finally
        {
            DisposeClient(client);
        }
    }

    private static void DisposeClient(IWorkBuddyClient client)
    {
        if (client is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }

    private sealed class WorkBuddyRunRecord
    {
        private readonly object _syncRoot = new();
        private readonly List<WorkBuddyRunEvent> _events = [];
        private WorkBuddyRunStatus _status;
        private string? _output;
        private string? _error;
        private DateTimeOffset? _completedAt;

        public WorkBuddyRunRecord(
            string id,
            int ownerId,
            string? remoteRunId,
            string prompt,
            string? sessionId,
            WorkBuddyConnectionOptions options,
            WorkBuddyRunStatus status,
            string? output,
            string? error)
        {
            Id = id;
            OwnerId = ownerId;
            RemoteRunId = remoteRunId;
            Prompt = prompt;
            SessionId = sessionId;
            Options = options;
            CreatedAt = DateTimeOffset.UtcNow;
            _status = status == WorkBuddyRunStatus.Unknown ? WorkBuddyRunStatus.Queued : status;
            _output = output;
            _error = error;
        }

        public string Id { get; }
        public int OwnerId { get; }
        public string? RemoteRunId { get; }
        public string Prompt { get; }
        public string? SessionId { get; }
        public WorkBuddyConnectionOptions Options { get; }
        public DateTimeOffset CreatedAt { get; }
        public bool IsTerminal => _status is WorkBuddyRunStatus.Completed
            or WorkBuddyRunStatus.Failed
            or WorkBuddyRunStatus.Cancelled;
        public string? Output => _output;

        public void AddEvent(WorkBuddyRunEvent item)
        {
            lock (_syncRoot)
            {
                _events.Add(item);
                if (_events.Count > 200)
                {
                    _events.RemoveAt(0);
                }

                if (!string.IsNullOrWhiteSpace(item.Text))
                {
                    _output = string.Concat(_output, item.Text);
                }

                if (!string.IsNullOrWhiteSpace(item.Error))
                {
                    _error = item.Error;
                }
            }
        }

        public void SetStatus(WorkBuddyRunStatus status, string? message)
        {
            lock (_syncRoot)
            {
                _status = status;
                if (status is WorkBuddyRunStatus.Completed
                    or WorkBuddyRunStatus.Failed
                    or WorkBuddyRunStatus.Cancelled)
                {
                    _completedAt ??= DateTimeOffset.UtcNow;
                }

                if (status == WorkBuddyRunStatus.Failed)
                {
                    _error = message;
                }
            }
        }

        public WorkBuddyRunSnapshot Snapshot()
        {
            lock (_syncRoot)
            {
                return new WorkBuddyRunSnapshot
                {
                    Id = Id,
                    OwnerId = OwnerId,
                    RemoteRunId = RemoteRunId,
                    Prompt = Prompt,
                    Status = _status,
                    SessionId = SessionId,
                    Output = _output,
                    Error = _error,
                    CreatedAt = CreatedAt,
                    CompletedAt = _completedAt,
                    Events = _events.ToArray()
                };
            }
        }
    }
}
