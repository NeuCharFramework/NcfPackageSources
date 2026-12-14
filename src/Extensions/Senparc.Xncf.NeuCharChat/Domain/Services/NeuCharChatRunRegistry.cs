/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatRunRegistry.cs
    File description: Related implementation.

    Created by: Senparc - 20261107

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261127
    Change description: v0.12.30 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261213
    Change description: Track owner-scoped run outcomes and snapshots for safe reconnect.

----------------------------------------------------------------*/

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;

namespace Senparc.Xncf.NeuCharChat.Domain.Services;

/// <summary>
/// Represents the Neu Char Chat Run Registry.
/// </summary>
public sealed class NeuCharChatRunRegistry
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan FinishedVisibility = TimeSpan.FromMinutes(5);
    private readonly ConcurrentDictionary<int, NeuCharChatRun> _runs = new();
    private readonly ConcurrentDictionary<int, (int UserId, DateTimeOffset Time, string Event, string Payload, string RequestId)> _finishedAt = new();

    /// <summary>
    /// Initializes the in-memory run registry and cancels active runs when the host stops.
    /// </summary>
    /// <param name="lifetime">The host lifetime used for shutdown cancellation.</param>
    public NeuCharChatRunRegistry(IHostApplicationLifetime lifetime)
    {
        lifetime.ApplicationStopping.Register(() =>
        {
            foreach (var run in _runs.Values)
                run.Cancellation.Cancel();
        });
    }

    /// <summary>
    /// Attempts to register one active run per session/user pair.
    /// </summary>
    /// <param name="sessionId">The chat session identifier.</param>
    /// <param name="userId">The owning administrator identifier.</param>
    /// <returns>The new run, or <see langword="null"/> when the session already has a run.</returns>
    public NeuCharChatRun TryBegin(int sessionId, int userId, string requestId = "")
    {
        var run = new NeuCharChatRun(sessionId, userId, requestId);
        if (!_runs.TryAdd(sessionId, run))
        {
            run.Cancellation.Dispose();
            return null;
        }

        _finishedAt.TryRemove(sessionId, out _);
        return run;
    }

    /// <summary>
    /// Finds an active run only when it belongs to the requested administrator.
    /// </summary>
    /// <param name="sessionId">The chat session identifier.</param>
    /// <param name="userId">The owner identifier.</param>
    /// <returns>The active run, or <see langword="null"/>.</returns>
    public NeuCharChatRun Find(int sessionId, int userId)
    {
        if (sessionId <= 0 || userId <= 0) return null;
        return _runs.TryGetValue(sessionId, out var run) && run.UserId == userId ? run : null;
    }

    /// <summary>
    /// Requests cancellation of an owner-scoped active run.
    /// </summary>
    /// <param name="sessionId">The chat session identifier.</param>
    /// <param name="userId">The owner identifier.</param>
    /// <returns><see langword="true"/> when an active run accepted the cancellation request.</returns>
    public bool Cancel(int sessionId, int userId)
    {
        var run = Find(sessionId, userId);
        if (run == null) return false;
        try
        {
            run.Cancellation.Cancel();
            return true;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
    }

    /// <summary>
    /// Returns current text/status for an owner-scoped run, retaining a short
    /// just-finished indication after removal.
    /// </summary>
    /// <param name="sessionId">The chat session identifier.</param>
    /// <param name="userId">The owner identifier.</param>
    /// <returns>The current run status.</returns>
    public NeuCharChatRunStatus GetStatus(int sessionId, int userId)
    {
        var run = Find(sessionId, userId);
        if (run == null)
        {
            var justFinished = _finishedAt.TryGetValue(sessionId, out var finished)
                && finished.UserId == userId && DateTimeOffset.UtcNow - finished.Time <= FinishedVisibility;
            return new NeuCharChatRunStatus(false, justFinished, "", "", "",
                justFinished ? finished.Event : "", justFinished ? finished.Payload : "", justFinished ? finished.RequestId : "");
        }

        lock (run.Gate)
        {
            return new NeuCharChatRunStatus(true, false, run.AssistantText, run.ThinkingText, run.StatusText, "", "", run.RequestId);
        }
    }

    /// <summary>
    /// Subscribes to a run's event channel and captures an initial state snapshot.
    /// </summary>
    /// <param name="run">The active run to observe.</param>
    /// <returns>A disposable listener containing the channel and initial snapshot JSON.</returns>
    public NeuCharChatRunListener Listen(NeuCharChatRun run)
    {
        var channel = Channel.CreateUnbounded<string>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });
        string snapshot;
        lock (run.Gate)
        {
            if (run.Closed)
                channel.Writer.TryComplete();
            else
                run.Subscribers.Add(channel);
            snapshot = JsonSerializer.Serialize(new
            {
                text = run.AssistantText,
                thinking = run.ThinkingText,
                trajectoryId = run.TrajectoryId,
                status = string.IsNullOrEmpty(run.StatusText) ? "任务仍在执行…" : run.StatusText
            }, JsonOptions);
        }

        return new NeuCharChatRunListener(channel, snapshot, () =>
        {
            lock (run.Gate) run.Subscribers.Remove(channel);
            channel.Writer.TryComplete();
        });
    }

    /// <summary>
    /// Mutates run state under its gate and publishes an event frame to subscribers.
    /// </summary>
    /// <param name="run">The active run.</param>
    /// <param name="eventName">The event name.</param>
    /// <param name="json">The serialized event payload.</param>
    /// <param name="mutate">Optional state mutation performed before publication.</param>
    public void Publish(NeuCharChatRun run, string eventName, string json, Action<NeuCharChatRun> mutate = null)
    {
        Channel<string>[] targets;
        lock (run.Gate)
        {
            mutate?.Invoke(run);
            if (eventName is "done" or "error" or "cancelled")
            {
                run.TerminalEvent = eventName;
                run.TerminalPayload = json;
            }
            targets = run.Subscribers.ToArray();
        }

        var frame = eventName + "\n" + json;
        foreach (var target in targets)
            target.Writer.TryWrite(frame);
    }

    /// <summary>
    /// Closes subscribers, removes the run, records a short just-finished window,
    /// and disposes the run cancellation source.
    /// </summary>
    /// <param name="run">The run to finish.</param>
    public void Finish(NeuCharChatRun run)
    {
        if (run == null) return;
        Channel<string>[] targets;
        lock (run.Gate)
        {
            if (run.Closed) return;
            run.Closed = true;
            targets = run.Subscribers.ToArray();
        }

        _finishedAt[run.SessionId] = (run.UserId, DateTimeOffset.UtcNow, run.TerminalEvent, run.TerminalPayload, run.RequestId);
        _runs.TryRemove(run.SessionId, out _);
        foreach (var target in targets)
            target.Writer.TryComplete();
        run.Cancellation.Dispose();
    }
}

public sealed class NeuCharChatRun
{
    /// <summary>
    /// Creates an active in-memory run for one owner-scoped chat session.
    /// </summary>
    /// <param name="sessionId">The chat session identifier.</param>
    /// <param name="userId">The owning administrator identifier.</param>
    public NeuCharChatRun(int sessionId, int userId, string requestId = "")
    {
        SessionId = sessionId;
        UserId = userId;
        RequestId = requestId;
        Cancellation = new CancellationTokenSource();
    }

    public int SessionId { get; }
    public int UserId { get; }
    public string RequestId { get; }
    public CancellationTokenSource Cancellation { get; }
    public object Gate { get; } = new();
    public List<Channel<string>> Subscribers { get; } = new();
    public string AssistantText { get; set; } = "";
    public string ThinkingText { get; set; } = "";
    public string StatusText { get; set; } = "";
    public int TrajectoryId { get; set; }
    public bool Closed { get; set; }
    public string TerminalEvent { get; set; } = "";
    public string TerminalPayload { get; set; } = "";
    public CancellationToken Token => Cancellation.Token;
}

public sealed record NeuCharChatRunStatus(
    bool Running, bool JustFinished, string Text, string Thinking, string Status,
    string TerminalEvent, string TerminalPayload, string RequestId);

public sealed class NeuCharChatRunListener : IDisposable
{
    private readonly Action _dispose;

    /// <summary>
    /// Initializes a run listener with its event channel, initial snapshot, and cleanup callback.
    /// </summary>
    /// <param name="channel">The channel receiving serialized event frames.</param>
    /// <param name="snapshotJson">The initial run-state snapshot JSON.</param>
    /// <param name="dispose">The callback that unregisters and completes the channel.</param>
    public NeuCharChatRunListener(Channel<string> channel, string snapshotJson, Action dispose)
    {
        Channel = channel;
        SnapshotJson = snapshotJson;
        _dispose = dispose;
    }

    public Channel<string> Channel { get; }
    public string SnapshotJson { get; }
    /// <inheritdoc/>
    public void Dispose() => _dispose();
}
