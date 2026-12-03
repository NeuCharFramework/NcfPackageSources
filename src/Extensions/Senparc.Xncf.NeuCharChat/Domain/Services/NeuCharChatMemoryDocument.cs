/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatMemoryDocument.cs
    File description: NeuCharChatMemoryDocument related definitions and implementation

    Created by: Senparc - 20261103

    Modified by: Senparc - 20261103
    Change description: v0.12.15 Updated module behavior and related support.

    Modified by: Senparc - 20261105
    Change description: v0.12.26 Updated module behavior and related support.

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

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Senparc.Ncf.Core.Exceptions;

namespace Senparc.Xncf.NeuCharChat.Domain.Services;

public sealed record NeuCharChatMemoryEntry(
    string Key, string Text, string Topic, string Tier, bool Pinned, DateTimeOffset UpdatedAt)
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string WorkspaceId { get; init; } = "";
    public string Kind { get; init; } = "preference";
    public int Version { get; init; } = 1;
    public int? SourceMessageId { get; init; }
    public int? SourceSessionId { get; init; }
    public string Evidence { get; init; } = "";
    public string Source { get; init; } = "manual";
    public DateTimeOffset? ExpiresAt { get; init; }
}

public enum NeuCharChatMemoryMode { Off = 0, ReadOnly = 1, Learn = 2 }
public sealed record NeuCharChatMemoryRevision(string EntryId, int Version, string Action,
    string Source, DateTimeOffset At, NeuCharChatMemoryEntry Before, NeuCharChatMemoryEntry After);

public sealed class NeuCharChatMemoryProfile
{
    public string Revision { get; set; } = "";
    public string SystemMessage { get; set; } = "";
    public List<NeuCharChatMemoryEntry> Entries { get; set; } = new();
    public Dictionary<int, bool> Sessions { get; set; } = new();
    public Dictionary<int, NeuCharChatMemoryMode> SessionModes { get; set; } = new();
    public List<NeuCharChatMemoryRevision> History { get; set; } = new();

    /// <summary>
    /// Resolves the effective mode for a session, preserving the legacy boolean
    /// session flag as Learn when no explicit mode exists.
    /// </summary>
    /// <param name="sessionId">The chat session identifier.</param>
    /// <returns>The effective memory mode.</returns>
    public NeuCharChatMemoryMode ModeFor(int sessionId) => SessionModes.TryGetValue(sessionId, out var mode)
        ? mode : Sessions.GetValueOrDefault(sessionId) ? NeuCharChatMemoryMode.Learn : NeuCharChatMemoryMode.Off;

    /// <summary>
    /// Appends a bounded audit revision describing an added, updated, or deleted entry.
    /// </summary>
    /// <param name="before">The previous entry, or <see langword="null"/> for an addition.</param>
    /// <param name="after">The new entry, or <see langword="null"/> for a deletion.</param>
    /// <param name="source">The operation source label.</param>
    public void Record(NeuCharChatMemoryEntry before, NeuCharChatMemoryEntry after, string source)
    {
        if (after == null)
        {
            History.RemoveAll(item => item.EntryId == before.Id);
            before = before with { Text = "", Evidence = "", Topic = "", SourceMessageId = null, SourceSessionId = null };
        }
        History.Add(new(after?.Id ?? before.Id, after?.Version ?? before.Version + 1,
            before == null ? "add" : after == null ? "delete" : "update", source, DateTimeOffset.UtcNow, before, after));
        if (History.Count > 100) History.RemoveRange(0, History.Count - 100);
    }
}

public sealed record NeuCharChatMemoryChange(
    string Key, string Text, string Topic, string Tier, string Evidence, bool Remove)
{
    public string Scope { get; init; } = "global";
    public string Kind { get; init; } = "preference";
}

public sealed record NeuCharChatMemoryMergeResult(bool Changed, string Reason, int GlobalChanges, int WorkspaceChanges)
{
    public bool RequiresReview { get; init; }
}

public sealed class NeuCharChatMemoryValidationException : NcfExceptionBase
{
    public string Reason { get; }
    public NeuCharChatMemoryValidationException(string reason) : base("Memory update rejected: " + reason) => Reason = reason;
}

public static class NeuCharChatMemoryDocument
{
    public const int MaxEntries = 80;
    public const int MaxMarkdownCharacters = 32000;
    // UTF-8 bytes are a conservative token bound for byte-based tokenizers, not measured usage.
    public const int ContextByteBudget = 2400;
    private static readonly JsonSerializerOptions ContextJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly Regex KeyPattern = new("^[a-z0-9-]{1,64}$", RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));
    private static readonly Regex UnsafeAutomaticText = new(
        @"https?://|[\w.+-]+@[\w.-]+\.\w+|-----BEGIN|(?:sk-|ghp_|github_pat_)[a-zA-Z0-9]|password|secret|api.?key|token\s*[:=]|密码|密钥|身份证|银行卡|住址|手机号|病史|诊断|宗教|政治|性取向",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    /// <summary>
    /// Serializes memory entries into the editable Markdown representation grouped
    /// into Core, Topic, and Archive sections.
    /// </summary>
    /// <param name="entries">The entries to export.</param>
    /// <returns>The Markdown memory document.</returns>
    public static string Export(IEnumerable<NeuCharChatMemoryEntry> entries)
    {
        var all = entries.ToList();
        var result = new StringBuilder("# Memory\n\n## Core\n");
        foreach (var entry in all.Where(entry => entry.Tier == "core")) result.AppendLine("- " + entry.Text);
        foreach (var group in all.Where(entry => entry.Tier == "topic").GroupBy(entry => entry.Topic))
        {
            result.AppendLine("\n## Topic: " + group.Key);
            foreach (var entry in group) result.AppendLine("- " + entry.Text);
        }
        result.AppendLine("\n## Archive");
        foreach (var entry in all.Where(entry => entry.Tier == "archive")) result.AppendLine("- " + entry.Text);
        return result.ToString();
    }

    /// <summary>
    /// Parses the constrained Markdown memory format and creates pinned manual entries.
    /// </summary>
    /// <param name="markdown">The Markdown document to parse.</param>
    /// <returns>The parsed entries.</returns>
    /// <exception cref="NcfExceptionBase">Thrown when size, headings, lines, duplicates, or entry count are invalid.</exception>
    public static List<NeuCharChatMemoryEntry> Parse(string markdown)
    {
        if (markdown == null || markdown.Length > MaxMarkdownCharacters)
            throw new NcfExceptionBase("Memory.md exceeds 32000 characters.");
        var entries = new List<NeuCharChatMemoryEntry>();
        var tier = "core";
        var topic = "";
        foreach (var line in markdown.Replace("\r\n", "\n").Split('\n').Select(line => line.Trim()))
        {
            if (line.Length == 0 || line == "# Memory") continue;
            if (line is "## Core" or "## Archive")
            {
                tier = line == "## Core" ? "core" : "archive";
                topic = "";
                continue;
            }
            if (line.StartsWith("## Topic: ", StringComparison.Ordinal))
            {
                tier = "topic";
                topic = line[10..].Trim();
                if (topic.Length is < 1 or > 40) throw new NcfExceptionBase("Memory topic requires 1-40 characters.");
                continue;
            }
            if (!line.StartsWith("- ", StringComparison.Ordinal) || line.Length is < 3 or > 302)
                throw new NcfExceptionBase("Memory requires '- text' lines (1-300 characters) under Core, Topic or Archive headings.");
            entries.Add(new NeuCharChatMemoryEntry(Guid.NewGuid().ToString("N"), line[2..], topic, tier, true, DateTimeOffset.UtcNow));
        }
        if (entries.Count > MaxEntries) throw new NcfExceptionBase("Memory allows at most 80 entries.");
        if (entries.Select(entry => entry.Text).Distinct(StringComparer.Ordinal).Count() != entries.Count)
            throw new NcfExceptionBase("Duplicate Memory text. Keep one entry per fact.");
        return entries;
    }

    /// <summary>
    /// Calculates lexical relevance from topic and text terms, including Chinese
    /// bigram matching and a topic exact-match bonus.
    /// </summary>
    /// <param name="entry">The memory entry to score.</param>
    /// <param name="query">The retrieval query.</param>
    /// <returns>A non-negative relevance score.</returns>
    public static int Relevance(NeuCharChatMemoryEntry entry, string query)
    {
        var terms = Regex.Matches((query ?? "").ToLowerInvariant(), @"[\p{L}\p{N}]{2,}")
            .SelectMany(match => new[] { match.Value }.Concat(
                match.Value.Any(character => character is >= '\u3400' and <= '\u9fff')
                    ? Enumerable.Range(0, match.Value.Length - 1).Select(index => match.Value.Substring(index, 2))
                    : Array.Empty<string>()))
            .Distinct().Take(100).ToArray();
        return (entry.Topic.Length > 0
            && (query ?? "").Contains(entry.Topic, StringComparison.OrdinalIgnoreCase) ? 2 : 0) + terms.Count(term =>
            (entry.Topic + " " + entry.Text).Contains(term, StringComparison.OrdinalIgnoreCase)
            || term.Contains(entry.Topic, StringComparison.OrdinalIgnoreCase) && entry.Topic.Length > 0);
    }

    /// <summary>
    /// Selects relevant/core entries and serializes them within the conservative
    /// UTF-8 context byte budget.
    /// </summary>
    /// <param name="entries">The eligible memory entries.</param>
    /// <param name="query">The current retrieval query.</param>
    /// <returns>Serialized context JSON, or an empty string when nothing is selected.</returns>
    public static string BuildContext(IEnumerable<NeuCharChatMemoryEntry> entries, string query)
    {
        var result = new List<object>();
        var used = 2;
        var coreUsed = 0;
        var selected = entries.Where(entry => entry.Tier == "core" || entry.Tier == "topic" && Relevance(entry, query) > 0)
            .OrderBy(entry => entry.Tier == "core" ? 0 : 1)
            .ThenByDescending(entry => Relevance(entry, query)).ThenByDescending(entry => entry.Pinned)
            .ThenByDescending(entry => entry.UpdatedAt);
        foreach (var entry in selected)
        {
            var item = new { entry.Tier, entry.Topic, entry.Text };
            var bytes = Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(item, ContextJson)) + 1;
            if (entry.Tier == "core" && coreUsed + bytes > ContextByteBudget / 2) continue;
            if (used + bytes > ContextByteBudget) continue;
            used += bytes;
            if (entry.Tier == "core") coreUsed += bytes;
            result.Add(item);
        }
        return result.Count == 0 ? "" : JsonSerializer.Serialize(result, ContextJson);
    }

    /// <summary>
    /// Validates the strict two-property memory extraction envelope and returns
    /// its intent and raw changes array.
    /// </summary>
    /// <param name="json">The model-produced extraction JSON.</param>
    /// <returns>The validated intent and changes JSON.</returns>
    /// <exception cref="NeuCharChatMemoryValidationException">Thrown when the envelope is invalid.</exception>
    public static (string Intent, string Changes) ReadExtraction(string json)
    {
        if (json == null || json.Length > 12000)
            throw new NeuCharChatMemoryValidationException("invalid-change");
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != 2
            || !root.TryGetProperty("intent", out var intent) || intent.ValueKind != JsonValueKind.String
            || !root.TryGetProperty("changes", out var changes) || changes.ValueKind != JsonValueKind.Array
            || intent.GetString() is not ("update" or "defer" or "none")
            || intent.GetString() != "update" && changes.GetArrayLength() != 0)
            throw new NeuCharChatMemoryValidationException("invalid-change");
        return (intent.GetString(), changes.GetRawText());
    }

    /// <summary>
    /// Applies validated automatic memory changes and reports whether the profile changed.
    /// </summary>
    /// <param name="profile">The profile to mutate.</param>
    /// <param name="json">The serialized changes array.</param>
    /// <param name="userMessage">The user message used for intent/evidence checks.</param>
    /// <param name="workspaceId">The active workspace scope.</param>
    /// <param name="sourceMessageId">The source user message identifier.</param>
    /// <param name="sourceSessionId">The source chat session identifier.</param>
    /// <returns><see langword="true"/> when entries changed.</returns>
    public static bool Merge(NeuCharChatMemoryProfile profile, string json, string userMessage,
        string workspaceId = "", int? sourceMessageId = null, int? sourceSessionId = null) =>
        MergeWithResult(profile, json, userMessage, workspaceId, sourceMessageId, sourceSessionId).Changed;

    /// <summary>
    /// Validates and merges bounded memory changes, tracks revisions, determines
    /// whether assistant-derived changes require review, and returns change counts.
    /// </summary>
    /// <param name="profile">The profile to mutate.</param>
    /// <param name="json">The serialized changes array.</param>
    /// <param name="userMessage">The user message providing intent and evidence.</param>
    /// <param name="workspaceId">The active workspace scope.</param>
    /// <param name="sourceMessageId">The source message identifier.</param>
    /// <param name="sourceSessionId">The source session identifier.</param>
    /// <param name="recentMessages">Recent conversation evidence used for reference resolution.</param>
    /// <returns>The merge result, reason, change counts, and review requirement.</returns>
    /// <exception cref="NeuCharChatMemoryValidationException">Thrown when changes fail validation or capacity limits.</exception>
    public static NeuCharChatMemoryMergeResult MergeWithResult(NeuCharChatMemoryProfile profile, string json, string userMessage,
        string workspaceId = "", int? sourceMessageId = null, int? sourceSessionId = null,
        IReadOnlyList<NeuCharChatMemorySource> recentMessages = null)
    {
        if (json == null || json.Length > 12000) throw new NcfExceptionBase("Memory updater returned oversized output.");
        var changes = JsonSerializer.Deserialize<List<NeuCharChatMemoryChange>>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true, UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow })
            ?? throw new NcfExceptionBase("Memory updater returned null.");
        if (changes.Count > 5) throw new NcfExceptionBase("Memory updater returned too many changes.");
        NeuCharChatMemorySource EvidenceSource(string evidence) =>
            string.IsNullOrWhiteSpace(evidence) ? null
            : (userMessage ?? "").Contains(evidence, StringComparison.Ordinal)
                ? new(sourceMessageId ?? 0, "user", userMessage)
                : recentMessages?.Where(source => source.Role is "user" or "assistant"
                        && source.Text.Contains(evidence, StringComparison.Ordinal))
                    .OrderBy(source => source.Role == "user" ? 0 : 1)
                    .ThenByDescending(source => source.MessageId).FirstOrDefault();
        foreach (var change in changes)
        {
            if (change == null || change.Key == null || !KeyPattern.IsMatch(change.Key)
                || string.IsNullOrWhiteSpace(change.Evidence) || change.Evidence.Length > 600
                || EvidenceSource(change.Evidence) == null
                || change.Tier is not ("core" or "topic")
                || string.IsNullOrWhiteSpace(change.Text) || change.Text.Length > 300
                || change.Topic == null || change.Topic.Length > 40 || change.Tier == "topic" && change.Topic.Length == 0
                || change.Text.Any(char.IsControl) || change.Topic.Any(char.IsControl)
                || change.Scope is not ("global" or "workspace")
                || change.Scope == "workspace" && string.IsNullOrEmpty(workspaceId)
                || change.Kind is not ("preference" or "decision" or "project" or "reference")
                || change.Kind is not ("preference" or "reference") && change.Scope != "workspace"
                || change.Remove && !Regex.IsMatch(userMessage ?? "", @"忘记|删除|不要再|forget|remove|delete",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100))
                || UnsafeAutomaticText.IsMatch(change.Text + " " + change.Evidence))
                throw new NeuCharChatMemoryValidationException("invalid-change");
        }
        var updated = profile.Entries.ToList();
        var revisions = new List<(NeuCharChatMemoryEntry Before, NeuCharChatMemoryEntry After)>();
        var pinned = false;
        var requiresReview = false;
        foreach (var change in changes)
        {
            var scope = change.Scope == "workspace" ? workspaceId : "";
            var previous = updated.Find(entry => entry.Key == change.Key && entry.WorkspaceId == scope);
            if (previous?.Pinned == true || updated.Any(entry => entry.Pinned && entry.Text == change.Text && entry.WorkspaceId == scope))
            {
                pinned = true;
                continue;
            }
            if (!change.Remove && updated.Any(entry =>
                entry.Text == change.Text && entry.Topic == change.Topic && entry.Tier == change.Tier && entry.WorkspaceId == scope)) continue;
            var source = EvidenceSource(change.Evidence);
            if (previous != null) updated.Remove(previous);
            NeuCharChatMemoryEntry next = null;
            if (!change.Remove)
            {
                next = new NeuCharChatMemoryEntry(change.Key, change.Text, change.Topic, change.Tier, false, DateTimeOffset.UtcNow)
                {
                    Id = previous?.Id ?? Guid.NewGuid().ToString("N"), Version = (previous?.Version ?? 0) + 1,
                    WorkspaceId = scope, Kind = change.Kind, Source = source.Role + "-message",
                    SourceMessageId = source.MessageId > 0 ? source.MessageId : null,
                    SourceSessionId = sourceSessionId, Evidence = change.Evidence
                };
                updated.Add(next);
            }
            if (previous != null || next != null)
            {
                revisions.Add((previous, next));
                requiresReview |= source.Role == "assistant";
            }
        }
        if (updated.Count > MaxEntries) throw new NeuCharChatMemoryValidationException("capacity");
        if (updated.SequenceEqual(profile.Entries))
            return new(false, changes.Count == 0 ? "no-candidates" : pinned ? "pinned" : "no-difference", 0, 0);
        profile.Entries = updated;
        foreach (var revision in revisions) profile.Record(revision.Before, revision.After, "automatic");
        return new(true, "saved", revisions.Count(item => (item.After ?? item.Before).WorkspaceId.Length == 0),
            revisions.Count(item => (item.After ?? item.Before).WorkspaceId.Length > 0))
        { RequiresReview = requiresReview };
    }
}
