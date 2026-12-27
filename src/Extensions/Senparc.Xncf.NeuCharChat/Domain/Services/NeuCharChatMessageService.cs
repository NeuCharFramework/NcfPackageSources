/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatMessageService.cs
    File description: Related implementation.

    Created by: Senparc - 20260325

    Modified by: Senparc - 20260915
    Change description: v0.8.0 Updated module behavior and related support.

    Modified by: Senparc - 20261005
    Change description: v0.10.1 0.10.1 Enhanced Senparc.Xncf.NeuCharChat functionality and compatibility

    Modified by: Senparc - 20261103
    Change description: v0.12.15 add comprehensive unit tests for NeuCharChatWorkspaceAssetService functionality

    Modified by: Senparc - 20261105
    Change description: v0.12.26 Updated module behavior and related support.

    Modified by: Senparc - 20261110
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261110
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261111
    Change description: v0.12.28 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261124
    Change description: v0.12.29 Improved NeuCharChat, system log analysis, workflow commands, and workspace asset operations.

    Modified by: Senparc - 20261125
    Change description: v0.12.29 Improved NeuCharChat conversation loading and command parameter feedback.

    Modified by: Senparc - 20261127
    Change description: v0.12.30 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261227
    Change description: v1.2.0-preview.9 Extend Senparc.Xncf.NeuCharChat capabilities and integration behavior.

----------------------------------------------------------------*/
using Microsoft.EntityFrameworkCore;
using Senparc.Xncf.NeuCharChat.ACL;
using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;
using Senparc.Ncf.Service;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel.Dto;
using Microsoft.Extensions.DependencyInjection;
using Senparc.Xncf.PromptRange.Abstractions.References;
using Senparc.Xncf.Workspace.Abstractions;
using Senparc.Ncf.Core.Exceptions;
using Senparc.CO2NET.Trace;

namespace Senparc.Xncf.NeuCharChat.Domain.Services
{
    /// <summary>
    /// Represents the Neu Char Chat Message Service.
    /// </summary>
    public class NeuCharChatMessageService : BaseClientService<NeuCharChatMessage>
    {
        public NeuCharChatMessageService(INeuCharChatMessageRepository repository, IServiceProvider serviceProvider)
            : base(repository, serviceProvider)
        {
        }

        /// <summary>
        /// Stores the get session messages.
        /// </summary>

        /// Stores the get session messages.

        public async Task<(List<NeuCharChatMessage> messages, int totalCount)> GetSessionMessagesAsync(int sessionId, int pageIndex = 0, int pageSize = 50)
        {
            if (pageIndex == 0)
            {
                var allMessages = await base.GetFullListAsync(
                    m => m.SessionId == sessionId,
                    "Sequence ASC");
                return (allMessages.ToList(), allMessages.Count());
            }
            else
            {
                var result = await base.GetObjectListAsync(
                    pageIndex,
                    pageSize,
                    m => m.SessionId == sessionId,
                    m => m.Sequence,
                    Ncf.Core.Enums.OrderingType.Ascending);
                return (result.ToList(), result.TotalCount);
            }
        }

        /// <summary>
        /// Stores the get next sequence.
        /// </summary>
        public async Task<int> GetNextSequenceAsync(int sessionId)
        {
            var messages = await base.GetFullListAsync(m => m.SessionId == sessionId);
            var maxSequence = messages.Any() ? messages.Max(m => m.Sequence) : 0;
            return maxSequence + 1;
        }

        /// <summary>
        /// Stores the add message.
        /// </summary>

        /// <param name="roleType">roletype</param>
        /// Stores the add message.

        public async Task<NeuCharChatMessage> AddMessageAsync(
            int sessionId,
            ChatMessageRoleType roleType,
            string content,
            string modelIdentifier = null,
            int? trajectoryId = null,
            int? trajectorySequence = null,
            IReadOnlyList<NeuCharChatAttachment> attachments = null,
            IReadOnlyList<PromptReference> promptReferences = null)
        {
            if (promptReferences?.Count > 0)
            {
                if (roleType != ChatMessageRoleType.User)
                    throw new ArgumentException("Only user messages may declare prompt references.");
                var references = _serviceProvider.GetService<IPromptReferenceService>()
                    ?? throw new InvalidOperationException("PromptRange is unavailable. Remove prompt references to send plain text.");
                await references.ValidateAsync(content, promptReferences);
            }
            var sequence = await GetNextSequenceAsync(sessionId);
            var message = new NeuCharChatMessage(
                sessionId,
                roleType,
                content,
                sequence,
                modelIdentifier,
                trajectoryId,
                trajectorySequence);
            message.SetAttachments(attachments);
            message.SetPromptReferences(promptReferences);
            await base.SaveObjectAsync(message);
            return message;
        }

        /// <summary>
        /// Associates a message with an optional trajectory and sequence position.
        /// </summary>
        /// <param name="messageId">The message identifier.</param>
        /// <param name="trajectoryId">The trajectory identifier, or <see langword="null"/> to clear it.</param>
        /// <param name="trajectorySequence">The trajectory sequence, or <see langword="null"/> to clear it.</param>
        /// <returns><see langword="true"/> when the message was found and updated.</returns>
        public async Task<bool> SetTrajectoryAsync(int messageId, int? trajectoryId, int? trajectorySequence)
        {
            var message = await base.GetObjectAsync(m => m.Id == messageId);
            if (message == null)
            {
                return false;
            }

            message.SetTrajectory(trajectoryId, trajectorySequence);
            await base.SaveObjectAsync(message);
            return true;
        }

        /// <summary>
        /// Scores a prompt reference with the next completed assistant response,
        /// after verifying user ownership and reference membership.
        /// </summary>
        /// <param name="userId">The administrator requesting the score.</param>
        /// <param name="messageId">The user message containing the reference.</param>
        /// <param name="promptItemId">The referenced prompt-item identifier.</param>
        /// <returns>The AI-generated prompt reference score.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when authorization, message, reference, reply, or PromptRange validation fails.</exception>
        public async Task<PromptReferenceInfo> ScorePromptReferenceWithAIAsync(int userId, int messageId, int promptItemId)
        {
            if (userId <= 0) throw new NcfExceptionBase("Sign in to score a prompt.");
            var message = await GetObjectAsync(item => item.Id == messageId)
                ?? throw new NcfExceptionBase("Message not found.");
            var session = await _serviceProvider.GetRequiredService<NeuCharChatSessionService>()
                .GetSessionByIdAsync(message.SessionId, userId);
            if (session == null || message.RoleType != ChatMessageRoleType.User ||
                !message.GetPromptReferences().Any(reference => reference.PromptItemId == promptItemId))
                throw new NcfExceptionBase("Message or prompt reference is not accessible.");
            var following = await GetObjectListAsync(1, 1,
                item => item.SessionId == message.SessionId && item.Sequence > message.Sequence,
                item => item.Sequence, Ncf.Core.Enums.OrderingType.Ascending);
            var result = following.FirstOrDefault();
            if (result?.RoleType != ChatMessageRoleType.Assistant || string.IsNullOrWhiteSpace(result.Content))
                throw new NcfExceptionBase("This prompt reference has no completed reply to score.");
            var provider = _serviceProvider.GetService<IPromptReferenceService>()
                ?? throw new NcfExceptionBase("PromptRange is unavailable.");
            return await provider.ScoreWithAIAsync(promptItemId, message.Content, result.Content);
        }

        /// <summary>
        /// Replaces overlapping prompt references on an owner-scoped user message,
        /// validates the resulting ranges, and persists the updated reference list.
        /// </summary>
        /// <param name="userId">The administrator requesting the update.</param>
        /// <param name="messageId">The user message identifier.</param>
        /// <param name="reference">The reference to add.</param>
        /// <returns>The updated message DTO.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when access or PromptRange validation fails.</exception>
        public async Task<NeuCharChatMessageDto> AttachPromptReferenceAsync(
            int userId, int messageId, PromptReference reference)
        {
            if (userId <= 0) throw new NcfExceptionBase("Sign in to attach a prompt.");
            var message = await GetObjectAsync(item => item.Id == messageId)
                ?? throw new NcfExceptionBase("Message not found.");
            var session = await _serviceProvider.GetRequiredService<NeuCharChatSessionService>()
                .GetSessionByIdAsync(message.SessionId, userId);
            if (session == null) throw new NcfExceptionBase("Message is not accessible.");
            var provider = _serviceProvider.GetService<IPromptReferenceService>()
                ?? throw new NcfExceptionBase("PromptRange is unavailable.");

            var references = message.GetPromptReferences().ToList();
            references.RemoveAll(item =>
                item.Start < reference.Start + reference.Length &&
                reference.Start < item.Start + item.Length);
            references.Add(reference);
            references = references.OrderBy(item => item.Start).ToList();
            await provider.ValidateAsync(message.Content, references);
            message.SetPromptReferences(references);
            await base.SaveObjectAsync(message);
            return NeuCharChatMessageDto.CreateFromEntity(message);
        }

        /// <summary>
        /// Converts workspace-change and agent-task trajectory events into bounded
        /// attachment metadata for the completed chat response.
        /// </summary>
        /// <param name="sessionId">The chat session whose workspace was used.</param>
        /// <param name="harness">The harness result containing trajectory events.</param>
        /// <returns>Distinct task/action and workspace artifact attachments.</returns>
        public async Task<IReadOnlyList<NeuCharChatAttachment>> CollectWorkspaceArtifactsAsync(
            int sessionId, NeuCharChatHarnessResult harness)
        {
            var session = await _serviceProvider.GetRequiredService<NeuCharChatSessionService>()
                .GetObjectAsync(item => item.Id == sessionId);
            var trajectoryEvents = harness?.TrajectoryEvents?.ToList()
                ?? new List<NeuCharChatTrajectoryEventDto>();
            if (session != null && harness?.TrajectoryId > 0)
            {
                var trajectoryService = _serviceProvider.GetService<NeuCharChatTrajectoryService>();
                if (trajectoryService != null)
                {
                    var storedEvents = await trajectoryService.GetEventsAsync(
                        harness.TrajectoryId,
                        session.UserId,
                        pageSize: Math.Clamp(harness.TrajectorySequence + 1, 200, 10_000));
                    if (storedEvents.Count > 0)
                    {
                        trajectoryEvents = storedEvents
                            .Select(NeuCharChatTrajectoryEventDto.CreateFromEntity)
                            .Where(item => item != null)
                            .ToList();
                    }
                }
            }

            if (trajectoryEvents.Count == 0)
                return Array.Empty<NeuCharChatAttachment>();

            var storage = _serviceProvider.GetService<IWorkspaceStorage>();
            var changes = new Dictionary<string, WorkspaceArtifactChange>(StringComparer.Ordinal);
            var actions = new List<NeuCharChatAttachment>();
            foreach (var trajectoryEvent in trajectoryEvents)
            {
                if (string.IsNullOrWhiteSpace(trajectoryEvent.PayloadJson))
                    continue;
                if (string.Equals(trajectoryEvent.EventType, "tool.result", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        using var actionDocument = JsonDocument.Parse(trajectoryEvent.PayloadJson);
                        CollectChatTaskActions(actionDocument.RootElement, actions);
                    }
                    catch (JsonException error)
                    {
                        SenparcTrace.SendCustomLog("NeuCharChat.ActionArtifact",
                            $"Ignored invalid action payload: {error.Message}");
                    }
                }
                if (!string.Equals(trajectoryEvent.EventType, "tool.result", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(trajectoryEvent.EventType, "workspace.change", StringComparison.OrdinalIgnoreCase))
                    continue;

                try
                {
                    if (TryReadWorkspaceChanges(trajectoryEvent.PayloadJson, out var parsedChanges))
                    {
                        foreach (var change in parsedChanges)
                        {
                            AddWorkspaceChange(changes, change);
                        }
                    }
                }
                catch (JsonException error)
                {
                    SenparcTrace.SendCustomLog("NeuCharChat.WorkspaceArtifact",
                        $"Ignored invalid trajectory payload: {error.Message}");
                }
            }
            var result = actions
                .GroupBy(action => $"{action.ActionType}:{action.ActionTarget}")
                .Select(group => group.First())
                .Take(20)
                .ToList();
            if (session == null || storage == null || string.IsNullOrWhiteSpace(session.WorkspaceId))
                return result;
            foreach (var (path, change) in changes)
            {
                try
                {
                    var normalized = WorkspaceAssetPreviewBuilder.NormalizePath(path);
                    if (string.Equals(change.ChangeType, "deleted", StringComparison.OrdinalIgnoreCase))
                    {
                        result.Add(new NeuCharChatAttachment
                        {
                            RelativePath = normalized,
                            Name = Path.GetFileName(normalized),
                            ContentType = "",
                            IsWorkspaceArtifact = true,
                            ChangeType = change.ChangeType,
                            AddedLines = change.AddedLines,
                            RemovedLines = change.RemovedLines,
                            LineCountsExact = change.LineCountsExact,
                            PreviewKind = "file",
                            CreatedAt = DateTimeOffset.UtcNow
                        });
                        continue;
                    }
                    var metadata = await storage.GetFileInfoAsync(session.WorkspaceId, normalized);
                    if (metadata.IsDirectory) continue;
                    result.Add(new NeuCharChatAttachment
                    {
                        RelativePath = normalized,
                        Name = Path.GetFileName(normalized),
                        ContentType = WorkspaceTextFiles.ResolveContentType(normalized),
                        Size = metadata.Length,
                        ETag = metadata.ETag,
                        IsWorkspaceArtifact = true,
                        ChangeType = change.ChangeType,
                        AddedLines = change.AddedLines,
                        RemovedLines = change.RemovedLines,
                        LineCountsExact = change.LineCountsExact,
                        PreviewKind = WorkspaceTextFiles.Is3D(normalized) ? "3d"
                            : metadata.Length > 0 && WorkspaceTextFiles.ResolveContentType(normalized).StartsWith("image/")
                                ? "image"
                                : "file",
                        CreatedAt = DateTimeOffset.UtcNow
                    });
                }
                catch (Exception error) when (error is ArgumentException or IOException
                    or FileNotFoundException or DirectoryNotFoundException)
                {
                    SenparcTrace.SendCustomLog("NeuCharChat.WorkspaceArtifact",
                        $"Artifact unavailable: {path}; {error.Message}");
                }
            }
            return result;
        }

        private sealed record WorkspaceArtifactChange(
            string Path,
            string ChangeType,
            string PreviousRelativePath,
            int? AddedLines = null,
            int? RemovedLines = null,
            bool LineCountsExact = false);

        private static void AddWorkspaceChange(
            IDictionary<string, WorkspaceArtifactChange> changes,
            WorkspaceArtifactChange change)
        {
            if (change == null || string.IsNullOrWhiteSpace(change.Path))
                return;

            changes[change.Path] = change with
            {
                ChangeType = NormalizeWorkspaceChangeType(change.ChangeType)
            };
            if (!string.IsNullOrWhiteSpace(change.PreviousRelativePath)
                && !string.Equals(change.PreviousRelativePath, change.Path, StringComparison.Ordinal))
            {
                changes[change.PreviousRelativePath] = new WorkspaceArtifactChange(
                    change.PreviousRelativePath,
                    "deleted",
                    string.Empty);
            }
        }

        private static string NormalizeWorkspaceChangeType(string changeType) =>
            changeType?.Trim().ToLowerInvariant() switch
            {
                "added" or "created" => "created",
                "deleted" or "removed" => "deleted",
                "modified" or "updated" or "changed" => "changed",
                _ => "changed"
            };

        private static bool TryReadWorkspaceChanges(
            string payloadJson,
            out IReadOnlyList<WorkspaceArtifactChange> changes)
        {
            changes = Array.Empty<WorkspaceArtifactChange>();
            using var document = JsonDocument.Parse(payloadJson);
            var parsed = new List<WorkspaceArtifactChange>();
            CollectWorkspaceChanges(document.RootElement, parsed);
            changes = parsed;
            return parsed.Count > 0;
        }

        private static void CollectWorkspaceChanges(
            JsonElement element,
            ICollection<WorkspaceArtifactChange> changes)
        {
            if (element.ValueKind == JsonValueKind.String)
            {
                var nestedJson = element.GetString();
                if (string.IsNullOrWhiteSpace(nestedJson))
                    return;

                try
                {
                    using var nested = JsonDocument.Parse(nestedJson);
                    CollectWorkspaceChanges(nested.RootElement, changes);
                }
                catch (JsonException)
                {
                }

                return;
            }

            if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in element.EnumerateArray())
                {
                    CollectWorkspaceChanges(item, changes);
                }

                return;
            }

            if (element.ValueKind != JsonValueKind.Object)
                return;

            if (TryGetPropertyIgnoreCase(element, "change", out var changeElement)
                && changeElement.ValueKind == JsonValueKind.Object)
            {
                AddParsedChange(changes, changeElement);
            }

            if (TryGetPropertyIgnoreCase(element, "changes", out var changesElement)
                && changesElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var changeItem in changesElement.EnumerateArray())
                {
                    if (changeItem.ValueKind == JsonValueKind.Object)
                    {
                        AddParsedChange(changes, changeItem);
                    }
                }
            }

            if (TryGetPropertyIgnoreCase(element, "result", out var resultElement))
            {
                CollectWorkspaceChanges(resultElement, changes);
            }
        }

        private static void AddParsedChange(
            ICollection<WorkspaceArtifactChange> changes,
            JsonElement changeElement)
        {
            var path = GetStringProperty(changeElement, "path")
                ?? GetStringProperty(changeElement, "relativePath");
            if (string.IsNullOrWhiteSpace(path))
                return;

            changes.Add(new WorkspaceArtifactChange(
                path,
                GetStringProperty(changeElement, "changeType"),
                GetStringProperty(changeElement, "previousRelativePath"),
                GetNullableIntProperty(changeElement, "addedLines"),
                GetNullableIntProperty(changeElement, "removedLines"),
                GetBooleanProperty(changeElement, "lineCountsExact")));
        }

        private static bool TryGetPropertyIgnoreCase(
            JsonElement element,
            string name,
            out JsonElement value)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }

            value = default;
            return false;
        }

        private static string GetStringProperty(JsonElement element, string name) =>
            TryGetPropertyIgnoreCase(element, name, out var value)
                ? value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString()
                : null;

        private static int? GetNullableIntProperty(JsonElement element, string name)
        {
            if (!TryGetPropertyIgnoreCase(element, name, out var value))
                return null;
            return value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)
                ? number
                : int.TryParse(value.ToString(), out number) ? number : null;
        }

        private static bool GetBooleanProperty(JsonElement element, string name)
        {
            if (!TryGetPropertyIgnoreCase(element, name, out var value))
                return false;
            return value.ValueKind == JsonValueKind.True
                || string.Equals(value.ToString(), "true", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Recursively extracts agent-task action descriptors from arbitrary JSON payloads.
        /// </summary>
        /// <param name="element">The JSON element to inspect.</param>
        /// <param name="actions">The output action attachment list.</param>
        private static void CollectChatTaskActions(
            JsonElement element,
            List<NeuCharChatAttachment> actions)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray())
                    {
                        CollectChatTaskActions(item, actions);
                    }
                    break;
                case JsonValueKind.String:
                    var text = element.GetString();
                    if (string.IsNullOrWhiteSpace(text)
                        || (!text.Contains("admin-chat-action", StringComparison.Ordinal)
                            && !text.Contains("agents-task", StringComparison.Ordinal)))
                    {
                        break;
                    }
                    try
                    {
                        using var nested = JsonDocument.Parse(text);
                        CollectChatTaskActions(nested.RootElement, actions);
                    }
                    catch (JsonException)
                    {
                        var start = text.IndexOf('{', StringComparison.Ordinal);
                        var end = text.LastIndexOf('}');
                        if (start >= 0 && end > start)
                        {
                            try
                            {
                                using var embedded = JsonDocument.Parse(text[start..(end + 1)]);
                                CollectChatTaskActions(embedded.RootElement, actions);
                            }
                            catch (JsonException)
                            {
                            }
                        }
                    }
                    break;
                case JsonValueKind.Object:
                    if (element.TryGetProperty("task", out var task)
                        && task.ValueKind == JsonValueKind.Object)
                    {
                        var actionType = TryGetString(element, "type");
                        if (string.Equals(actionType, "agents-task", StringComparison.OrdinalIgnoreCase)
                            && TryGetInt32(task, "ChatTaskId", out var taskId)
                            && taskId > 0)
                        {
                            var groupName = TryGetString(task, "ChatGroupName");
                            actions.Add(new NeuCharChatAttachment
                            {
                                Name = string.IsNullOrWhiteSpace(groupName)
                                    ? $"ChatTask #{taskId}"
                                    : groupName,
                                ActionType = "agents-task",
                                ActionTargetId = taskId,
                                ActionTarget = taskId.ToString(),
                                PreviewKind = "action",
                                Notice = "Open the Agent task session",
                                CreatedAt = DateTimeOffset.UtcNow
                            });
                        }
                        else if (string.Equals(actionType, "workflow-run", StringComparison.OrdinalIgnoreCase))
                        {
                            var runId = TryGetString(task, "RunId");
                            var workflowId = TryGetInt32(task, "WorkflowId", out var ownerId) ? ownerId : 0;
                            if (!string.IsNullOrWhiteSpace(runId))
                            {
                                var workflowName = TryGetString(task, "WorkflowName");
                                actions.Add(new NeuCharChatAttachment
                                {
                                    Name = string.IsNullOrWhiteSpace(workflowName)
                                        ? $"Workflow #{workflowId}"
                                        : workflowName,
                                    ActionType = "workflow-run",
                                    ActionOwnerId = workflowId,
                                    ActionTarget = runId,
                                    PreviewKind = "action",
                                    Notice = "Open the Workflow run session",
                                    CreatedAt = DateTimeOffset.UtcNow
                                });
                            }
                        }
                        else if (string.Equals(actionType, "codebuddy-run", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(actionType, "workbuddy-run", StringComparison.OrdinalIgnoreCase))
                        {
                            var runId = TryGetString(task, "RunId");
                            if (!string.IsNullOrWhiteSpace(runId))
                            {
                                var ownerId = TryGetInt32(task, "OwnerId", out var parsedOwnerId)
                                    ? parsedOwnerId
                                    : 0;
                                actions.Add(new NeuCharChatAttachment
                                {
                                    Name = "CodeBuddy Code",
                                    ActionType = "codebuddy-run",
                                    ActionOwnerId = ownerId,
                                    ActionTarget = runId,
                                    PreviewKind = "action",
                                    Notice = "Open the CodeBuddy Code run session",
                                    CreatedAt = DateTimeOffset.UtcNow
                                });
                            }
                        }
                    }
                    foreach (var property in element.EnumerateObject())
                    {
                        if (!string.Equals(property.Name, "task", StringComparison.OrdinalIgnoreCase))
                        {
                            CollectChatTaskActions(property.Value, actions);
                        }
                    }
                    break;
            }
        }

        /// <summary>
        /// Reads an integer property from an object using case-insensitive property matching.
        /// </summary>
        /// <param name="element">The JSON object to inspect.</param>
        /// <param name="name">The property name.</param>
        /// <param name="value">Receives the parsed integer.</param>
        /// <returns><see langword="true"/> when the property exists and is an integer.</returns>
        private static bool TryGetInt32(JsonElement element, string name, out int value)
        {
            value = 0;
            foreach (var property in element.EnumerateObject())
            {
                if (!string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                    continue;
                return property.Value.TryGetInt32(out value);
            }
            return false;
        }

        /// <summary>
        /// Reads a string-like property from an object using case-insensitive matching.
        /// </summary>
        /// <param name="element">The JSON object to inspect.</param>
        /// <param name="name">The property name.</param>
        /// <returns>The string value, serialized value, or <see langword="null"/>.</returns>
        private static string TryGetString(JsonElement element, string name)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return property.Value.ValueKind == JsonValueKind.String
                        ? property.Value.GetString()
                        : property.Value.ToString();
                }
            }
            return null;
        }

        /// <summary>
        /// Stores the set message feedback.
        /// </summary>
        /// <summary>
        /// Sets feedback on a message without applying an owner check.
        /// </summary>
        /// <param name="messageId">The message identifier.</param>
        /// <param name="feedback">The feedback value.</param>
        /// <returns><see langword="true"/> when the message was found and updated.</returns>
        public async Task<bool> SetMessageFeedbackAsync(int messageId, MessageFeedbackType feedback)
        {
            var message = await base.GetObjectAsync(m => m.Id == messageId);
            if (message == null) return false;

            message.SetFeedback(feedback);
            await base.SaveObjectAsync(message);
            return true;
        }

        /// <summary>
        /// Stores the update message content.
        /// </summary>
        /// <summary>
        /// Replaces the persisted message content.
        /// </summary>
        /// <param name="messageId">The message identifier.</param>
        /// <param name="newContent">The replacement content.</param>
        /// <returns><see langword="true"/> when the message was found and updated.</returns>
        public async Task<bool> UpdateMessageContentAsync(int messageId, string newContent)
        {
            var message = await base.GetObjectAsync(m => m.Id == messageId);
            if (message == null) return false;

            message.UpdateContent(newContent);
            await base.SaveObjectAsync(message);
            return true;
        }

        /// <summary>
        /// Stores the delete session messages.
        /// </summary>
        /// <summary>
        /// Deletes every message associated with a chat session.
        /// </summary>
        /// <param name="sessionId">The chat session identifier.</param>
        /// <returns>The number of messages deleted.</returns>
        public async Task<int> DeleteSessionMessagesAsync(int sessionId)
        {
            var messages = await base.GetFullListAsync(m => m.SessionId == sessionId);

            foreach (var message in messages)
            {
                await base.DeleteObjectAsync(message);
            }

            return messages.Count();
        }

        /// <summary>
        /// Stores the delete messages.
        /// </summary>
        /// <summary>
        /// Deletes the distinct message identifiers that belong to a session.
        /// </summary>
        /// <param name="sessionId">The chat session identifier.</param>
        /// <param name="messageIds">The candidate message identifiers.</param>
        /// <returns>The number of existing messages deleted.</returns>
        public async Task<int> DeleteMessagesAsync(int sessionId, IEnumerable<int> messageIds)
        {
            var ids = (messageIds ?? Enumerable.Empty<int>()).Distinct().ToList();
            if (!ids.Any())
            {
                return 0;
            }

            var messages = await base.GetFullListAsync(m => m.SessionId == sessionId && ids.Contains(m.Id));
            var deletedCount = 0;

            foreach (var message in messages)
            {
                await base.DeleteObjectAsync(message);
                deletedCount++;
            }

            return deletedCount;
        }

        /// <summary>
        /// Stores the get last message.
        /// </summary>
        /// <summary>
        /// Returns the highest-sequence message in a session.
        /// </summary>
        /// <param name="sessionId">The chat session identifier.</param>
        /// <returns>The last message, or <see langword="null"/> when no messages exist.</returns>
        public async Task<NeuCharChatMessage> GetLastMessageAsync(int sessionId)
        {
            var messages = await base.GetFullListAsync(m => m.SessionId == sessionId, "Sequence DESC");
            return messages.FirstOrDefault();
        }

        /// <summary>
        /// Stores the get message count.
        /// </summary>
        /// <summary>
        /// Counts messages belonging to a session.
        /// </summary>
        /// <param name="sessionId">The chat session identifier.</param>
        /// <returns>The number of persisted messages.</returns>
        public async Task<int> GetMessageCountAsync(int sessionId)
        {
            var messages = await base.GetFullListAsync(m => m.SessionId == sessionId);
            return messages.Count();
        }

        /// <summary>
        /// Loads a message only when its session belongs to the requested administrator.
        /// </summary>
        /// <param name="messageId">The message identifier.</param>
        /// <param name="userId">The owning administrator identifier.</param>
        /// <returns>The owned message, or <see langword="null"/> when inaccessible.</returns>
        public async Task<NeuCharChatMessage> GetOwnedMessageAsync(int messageId, int userId)
        {
            if (messageId <= 0 || userId <= 0)
            {
                return null;
            }

            return await base.GetObjectAsync(m => m.Id == messageId && m.Session.UserId == userId);
        }

        /// <summary>
        /// Stores the set message feedback.
        /// </summary>
        /// <summary>
        /// Sets feedback on a message after verifying that its session belongs to the user.
        /// </summary>
        /// <param name="messageId">The message identifier.</param>
        /// <param name="userId">The owning administrator identifier.</param>
        /// <param name="feedback">The feedback value.</param>
        /// <returns><see langword="true"/> when the owned message was updated.</returns>
        public async Task<bool> SetMessageFeedbackAsync(int messageId, int userId, MessageFeedbackType feedback)
        {
            var message = await GetOwnedMessageAsync(messageId, userId);
            if (message == null) return false;

            message.SetFeedback(feedback);
            await base.SaveObjectAsync(message);
            return true;
        }

        /// <summary>
        /// Stores the search active history.
        /// </summary>
        /// <summary>
        /// Searches messages across the administrator's active sessions using the
        /// shared history search and bounded result limit.
        /// </summary>
        /// <param name="userId">The administrator identifier.</param>
        /// <param name="keyword">The search keyword.</param>
        /// <param name="limit">The maximum result count.</param>
        /// <returns>Matching history hits.</returns>
        public async Task<IReadOnlyList<NeuCharChatHistorySearchHit>> SearchActiveHistoryAsync(
            int userId,
            string keyword,
            int limit = NeuCharChatHistorySearch.DefaultLimit)
        {
            if (userId <= 0 || NeuCharChatHistorySearch.NormalizeKeyword(keyword).Length == 0)
            {
                return Array.Empty<NeuCharChatHistorySearchHit>();
            }

            var db = BaseData.BaseDB.BaseDataContext;
            var sessions = await db.Set<NeuCharChatSession>()
                .AsNoTracking()
                .Where(session => session.UserId == userId && session.Status == ChatSessionStatus.Active)
                .ToListAsync();
            if (sessions.Count == 0)
            {
                return Array.Empty<NeuCharChatHistorySearchHit>();
            }

            var sessionIds = sessions.Select(session => session.Id).ToList();
            var messages = await db.Set<NeuCharChatMessage>()
                .AsNoTracking()
                .Where(message => sessionIds.Contains(message.SessionId))
                .ToListAsync();
            return NeuCharChatHistorySearch.Search(sessions, messages, userId, keyword, limit);
        }

        /// <summary>
        /// Stores the search active tool calls.
        /// </summary>
        /// <summary>
        /// Searches tool-call trajectory events belonging to the administrator's
        /// active sessions and returns bounded history hits.
        /// </summary>
        /// <param name="userId">The administrator identifier.</param>
        /// <param name="keyword">The search keyword.</param>
        /// <param name="limit">The maximum result count.</param>
        /// <returns>Matching tool-call history hits.</returns>
        public async Task<IReadOnlyList<NeuCharChatHistorySearchHit>> SearchActiveToolCallsAsync(
            int userId,
            string keyword,
            int limit = NeuCharChatHistorySearch.DefaultLimit)
        {
            if (userId <= 0 || NeuCharChatHistorySearch.NormalizeKeyword(keyword).Length == 0)
            {
                return Array.Empty<NeuCharChatHistorySearchHit>();
            }

            var db = BaseData.BaseDB.BaseDataContext;
            var sessions = await db.Set<NeuCharChatSession>()
                .AsNoTracking()
                .Where(session => session.UserId == userId && session.Status == ChatSessionStatus.Active)
                .ToListAsync();
            if (sessions.Count == 0)
            {
                return Array.Empty<NeuCharChatHistorySearchHit>();
            }

            var sessionIds = sessions.Select(session => session.Id).ToList();
            var trajectories = await db.Set<NeuCharChatTrajectory>()
                .AsNoTracking()
                .Where(trajectory => trajectory.UserId == userId && sessionIds.Contains(trajectory.SessionId))
                .ToListAsync();
            if (trajectories.Count == 0)
            {
                return Array.Empty<NeuCharChatHistorySearchHit>();
            }

            var trajectoryIds = trajectories.Select(trajectory => trajectory.Id).ToList();
            var events = await db.Set<NeuCharChatTrajectoryEvent>()
                .AsNoTracking()
                .Where(item => trajectoryIds.Contains(item.TrajectoryId) && item.EventType == "tool.call")
                .ToListAsync();
            var messages = await db.Set<NeuCharChatMessage>()
                .AsNoTracking()
                .Where(message => sessionIds.Contains(message.SessionId) && message.TrajectoryId != null)
                .ToListAsync();
            return NeuCharChatHistorySearch.SearchToolCalls(sessions, trajectories, events, messages, userId, keyword, limit);
        }

        /// <summary>
        /// Stores the get message count by user.
        /// </summary>
        public async Task<List<(int UserId, int Count)>> GetMessageCountByUserAsync()
        {
            var db = base.BaseData.BaseDB.BaseDataContext;
            var perSession = await db.Set<NeuCharChatMessage>()
                .AsNoTracking()
                .GroupBy(m => m.SessionId)
                .Select(g => new { SessionId = g.Key, Count = g.Count() })
                .ToListAsync();

            var sessions = await db.Set<NeuCharChatSession>()
                .AsNoTracking()
                .Select(s => new { s.Id, s.UserId })
                .ToListAsync();

            var perSessionMap = perSession.ToDictionary(x => x.SessionId, x => x.Count);
            var result = new Dictionary<int, int>();
            foreach (var session in sessions)
            {
                if (perSessionMap.TryGetValue(session.Id, out var count))
                {
                    result[session.UserId] = (result.TryGetValue(session.UserId, out var existing) ? existing : 0) + count;
                }
            }
            return result.Select(kv => (kv.Key, kv.Value)).ToList();
        }
    }
}
