/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: ChatTaskStreamHub.cs
    File description: Related implementation.

    Created by: Senparc - 20260626

    Modified by: Senparc - 20260701
    Change description: v0.11.0-preview2 synchronize changes within the master/main baseline and complete recursive dependency version handling

    Modified by: Senparc - 20260702
    Change description: v0.11.0-preview2 synchronize changes within the master/main baseline and complete recursive dependency version handling

    Modified by: Senparc - 20260704
    Change description: v0.11.0-preview2 Updated module behavior and related support.

    Modified by: Senparc - 20260705
    Change description: v0.11.1-preview3 Updated module behavior and related support.

    Modified by: Senparc - 20260705
    Change description: v0.11.2-preview4 Updated module behavior and related support.

    Modified by: Senparc - 20260813
    Change description: v0.15.0-preview11 Updated module behavior and related support.

    Modified by: Senparc - 20260817
    Change description: v0.16.0 Updated module behavior and related support.

    Modified by: Senparc - 20260817
    Change description: v0.16.0 Updated module behavior and related support.

    Modified by: Senparc - 20260822
    Change description: v0.16.0 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.19.1 update AgentsManager with new features and improvements

    Modified by: Senparc - 20261119
    Change description: v0.19.4 Localized agent management and task surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.0.0 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Add admin chat-tool task orchestration and MCP-aware chat improvements.

----------------------------------------------------------------*/

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace Senparc.Xncf.AgentsManager.Domain.Services;

public sealed class ChatTaskStreamHub
{
    private const int MaxBufferedEvents = 2000;
    private static readonly TimeSpan StaleGroupTtl = TimeSpan.FromMinutes(30);

    private sealed class StreamGroup
    {
        public readonly object Sync = new();
        public readonly Queue<ChatTaskStreamEvent> Buffer = new();
        public readonly ConcurrentDictionary<Guid, Channel<ChatTaskStreamEvent>> Subscribers = new();
        public bool IsComplete;
        public DateTimeOffset LastEventAt = DateTimeOffset.Now;
    }

    private readonly ConcurrentDictionary<int, StreamGroup> _streams = new();

    /// <summary>
    /// Subscribes to one chat-task stream, optionally replaying buffered events before
    /// waiting for live events. The subscription is removed when enumeration ends.
    /// </summary>
    /// <param name="chatTaskId">The chat-task identifier to observe.</param>
    /// <param name="replayBuffered">Whether buffered events should be replayed.</param>
    /// <param name="cancellationToken">The subscription cancellation token.</param>
    /// <returns>An asynchronous sequence of task stream events.</returns>
    public async IAsyncEnumerable<ChatTaskStreamEvent> Subscribe(
        int chatTaskId,
        bool replayBuffered = true,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (chatTaskId <= 0)
        {
            yield break;
        }

        var group = _streams.GetOrAdd(chatTaskId, _ => new StreamGroup());
        var subscriptionId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<ChatTaskStreamEvent>();
        group.Subscribers[subscriptionId] = channel;

        List<ChatTaskStreamEvent> bufferedEvents;
        lock (group.Sync)
        {
            bufferedEvents = new List<ChatTaskStreamEvent>(group.Buffer.Count);
            foreach (var bufferedEvent in group.Buffer)
            {
                bufferedEvents.Add(bufferedEvent);
            }
        }

        DateTimeOffset? previousBufferedTimestamp = null;
        foreach (var bufferedEvent in bufferedEvents)
        {
            if (!replayBuffered)
            {
                break;
            }

            cancellationToken.ThrowIfCancellationRequested();

            var replayDelayMs = GetBufferedReplayDelayMilliseconds(bufferedEvent, previousBufferedTimestamp);
            if (replayDelayMs > 0)
            {
                await Task.Delay(replayDelayMs, cancellationToken);
            }

            previousBufferedTimestamp = bufferedEvent.Timestamp;
            yield return bufferedEvent;
        }

        try
        {
            await foreach (var item in channel.Reader.ReadAllAsync(cancellationToken))
            {
                yield return item;
            }
        }
        finally
        {
            group.Subscribers.TryRemove(subscriptionId, out _);
            CleanupStreamIfFinished(chatTaskId, group);
            SweepStaleGroups();
        }
    }

    /// <summary>
    /// Publishes one event to the task buffer and current subscribers.
    /// Final status events complete the stream and trigger cleanup after subscribers drain.
    /// </summary>
    /// <param name="item">The event to buffer and publish.</param>
    public void Publish(ChatTaskStreamEvent item)
    {
        if (item == null)
        {
            return;
        }

        var group = _streams.GetOrAdd(item.ChatTaskId, _ => new StreamGroup());
        lock (group.Sync)
        {
            group.Buffer.Enqueue(item);
            while (group.Buffer.Count > MaxBufferedEvents)
            {
                group.Buffer.Dequeue();
            }
            group.LastEventAt = DateTimeOffset.Now;
            if (IsTerminalStatusEvent(item))
            {
                group.IsComplete = true;
            }
        }

        if (group.Subscribers.IsEmpty)
        {
            if (group.IsComplete)
            {
                CleanupStreamIfFinished(item.ChatTaskId, group);
            }
            SweepStaleGroups();
            return;
        }

        foreach (var pair in group.Subscribers)
        {
            if (!pair.Value.Writer.TryWrite(item))
            {
                pair.Value.Writer.TryComplete();
                group.Subscribers.TryRemove(pair.Key, out _);
            }
        }

        if (group.IsComplete)
        {
            foreach (var pair in group.Subscribers)
            {
                pair.Value.Writer.TryComplete();
            }
            CleanupStreamIfFinished(item.ChatTaskId, group);
        }
    }

    /// <summary>
    /// Determines whether an event represents the final status of a stream.
    /// </summary>
    /// <param name="item">The event to inspect.</param>
    /// <returns><see langword="true"/> for a final status event.</returns>
    private static bool IsTerminalStatusEvent(ChatTaskStreamEvent item)
    {
        return item != null
            && string.Equals(item.EventType, "status", StringComparison.OrdinalIgnoreCase)
            && item.IsFinal;
    }

    /// <summary>
    /// Calculates a bounded delay that approximates the original cadence between replayed chunks.
    /// </summary>
    /// <param name="currentItem">The event currently being replayed.</param>
    /// <param name="previousTimestamp">The timestamp of the preceding buffered event.</param>
    /// <returns>The replay delay in milliseconds.</returns>
    private static int GetBufferedReplayDelayMilliseconds(
        ChatTaskStreamEvent currentItem,
        DateTimeOffset? previousTimestamp)
    {
        if (currentItem == null || !previousTimestamp.HasValue)
        {
            return 0;
        }

        //Legacy comment translated to English.
        if (!string.Equals(currentItem.EventType, "chunk", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        var rawGapMs = (currentItem.Timestamp - previousTimestamp.Value).TotalMilliseconds;
        if (rawGapMs <= 0 || rawGapMs > 300)
        {
            return 18;
        }

        var normalizedGap = (int)Math.Round(rawGapMs);
        if (normalizedGap < 12)
        {
            return 12;
        }

        if (normalizedGap > 48)
        {
            return 48;
        }

        return normalizedGap;
    }

    /// <summary>
    /// Removes a completed stream group once all subscribers have detached.
    /// </summary>
    /// <param name="chatTaskId">The task identifier associated with the group.</param>
    /// <param name="group">The stream group to evaluate.</param>
    private void CleanupStreamIfFinished(int chatTaskId, StreamGroup group)
    {
        if (!group.IsComplete || !group.Subscribers.IsEmpty)
        {
            return;
        }

        _streams.TryRemove(chatTaskId, out _);
    }

    /// <summary>
    /// Removes inactive groups that have no subscribers and have exceeded the stale-group lifetime.
    /// </summary>
    private void SweepStaleGroups()
    {
        var now = DateTimeOffset.Now;
        foreach (var pair in _streams)
        {
            var group = pair.Value;
            if (group.IsComplete || !group.Subscribers.IsEmpty)
            {
                continue;
            }

            if ((now - group.LastEventAt) < StaleGroupTtl)
            {
                continue;
            }

            if (_streams.TryGetValue(pair.Key, out var current) && ReferenceEquals(current, group))
            {
                foreach (var subscriber in current.Subscribers)
                {
                    subscriber.Value.Writer.TryComplete();
                }
                _streams.TryRemove(pair.Key, out _);
            }
        }
    }
}

public sealed class ChatTaskStreamEvent
{
    public string EventType { get; set; } = "chunk";
    public int ChatTaskId { get; set; }
    public int? HistoryId { get; set; }
    public int? FromAgentTemplateId { get; set; }
    public string FromParticipantKey { get; set; }
    public string FromParticipantKind { get; set; }
    public string FromAgentName { get; set; }
    public string ResponseId { get; set; }
    public string HumanRequestId { get; set; }
    public string HumanRequestType { get; set; }
    public string HumanToolName { get; set; }
    public string HumanToolArguments { get; set; }
    public string HumanParticipantKey { get; set; }
    public string HumanNeuBellItemId { get; set; }
    public bool? HumanApproved { get; set; }
    public string HumanReason { get; set; }
    public string Text { get; set; }
    public bool IsFinal { get; set; }
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public int TotalTokens { get; set; }
    public int ResponseMilliseconds { get; set; }
    public int RoundIndex { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.Now;
}
