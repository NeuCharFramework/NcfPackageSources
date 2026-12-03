/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatFineTuningEvidenceProvider.cs
    File description: Chat feedback to Fine-Tuning behavior evidence adapter

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Senparc.Xncf.AIKernel.Domain.Models.FineTuning;
using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;

namespace Senparc.Xncf.NeuCharChat.Domain.Services;

/// <summary>
/// Converts explicitly approved Chat replies into bounded Fine-Tuning evidence.
/// </summary>
public sealed class NeuCharChatFineTuningEvidenceProvider : IFineTuningBehaviorEvidenceProvider
{
    private readonly NeuCharChatSessionService _sessions;
    private readonly NeuCharChatMessageService _messages;

    public NeuCharChatFineTuningEvidenceProvider(
        NeuCharChatSessionService sessions,
        NeuCharChatMessageService messages)
    {
        _sessions = sessions;
        _messages = messages;
    }

    /// <inheritdoc />
    public string ProviderKey => "neuchar-chat-feedback";

    /// <inheritdoc />
    public async Task<FineTuningWorkspaceEvidenceSnapshot> CaptureAsync(
        FineTuningBehaviorEvidenceRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateRequest(request);
        cancellationToken.ThrowIfCancellationRequested();

        var active = await _sessions.GetUserActiveSessionsAsync(request.OwnerId, 1, 10_000)
            .ConfigureAwait(false);
        var archived = await _sessions.GetUserArchivedSessionsAsync(request.OwnerId, 1, 10_000)
            .ConfigureAwait(false);
        var sessions = active.sessions
            .Concat(archived.sessions)
            .Where(session => session.TenantId == request.TenantId
                && string.Equals(session.WorkspaceId, request.WorkspaceId, StringComparison.Ordinal))
            .ToList();
        if (sessions.Count == 0)
        {
            return EmptySnapshot(request, "No owner-scoped Chat sessions were found.");
        }

        var messages = new List<NeuCharChatMessage>();
        foreach (var session in sessions)
        {
            var sessionMessages = await _messages.GetSessionMessagesAsync(session.Id, 0, 100_000)
                .ConfigureAwait(false);
            messages.AddRange(sessionMessages.messages);
        }

        var examples = new List<FineTuningEvidenceExample>();
        var sourceHashes = new List<string>();
        var warnings = new List<string>();
        var skippedUnapproved = 0;

        foreach (var sessionGroup in messages
            .GroupBy(item => item.SessionId)
            .OrderBy(item => item.Key))
        {
            NeuCharChatMessage? pendingUser = null;
            foreach (var message in sessionGroup.OrderBy(item => item.Sequence))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (message.RoleType == ChatMessageRoleType.User)
                {
                    pendingUser = message;
                    continue;
                }

                if (pendingUser == null)
                    continue;

                var approval = message.UserFeedback switch
                {
                    MessageFeedbackType.Like => FineTuningEvidenceApproval.UserApproved,
                    MessageFeedbackType.Dislike => FineTuningEvidenceApproval.Rejected,
                    _ => FineTuningEvidenceApproval.Pending
                };
                if (request.RequireExplicitApproval
                    && approval != FineTuningEvidenceApproval.UserApproved)
                {
                    skippedUnapproved++;
                    pendingUser = null;
                    continue;
                }

                var sourceHash = Sha256(
                    $"{request.TenantId}|{request.OwnerId}|{request.WorkspaceId}|{request.SourceRevision}|"
                    + $"{message.SessionId}|{pendingUser.Id}|{message.Id}|{message.ModelIdentifier}");
                sourceHashes.Add(sourceHash);
                examples.Add(new FineTuningEvidenceExample(
                    $"chat-message-{message.Id}",
                    request.TenantId,
                    request.OwnerId,
                    request.WorkspaceId,
                    request.SourceRevision,
                    sourceHash,
                    pendingUser.Content,
                    message.Content,
                    approval));
                if (examples.Count >= request.MaxExamples)
                    break;
                pendingUser = null;
            }

            if (examples.Count >= request.MaxExamples)
                break;
        }

        if (skippedUnapproved > 0)
            warnings.Add($"{skippedUnapproved} Chat replies were excluded because they lacked explicit approval.");
        if (examples.Count == 0)
            warnings.Add("No explicitly approved Chat replies were found.");

        return new FineTuningWorkspaceEvidenceSnapshot(
            request.TenantId,
            request.OwnerId,
            request.WorkspaceId,
            request.SourceRevision,
            Sha256(string.Join("\n", sourceHashes.OrderBy(item => item, StringComparer.Ordinal))),
            examples,
            skippedUnapproved,
            warnings);
    }

    private static FineTuningWorkspaceEvidenceSnapshot EmptySnapshot(
        FineTuningBehaviorEvidenceRequest request,
        string warning) =>
        new(
            request.TenantId,
            request.OwnerId,
            request.WorkspaceId,
            request.SourceRevision,
            Sha256($"{request.TenantId}|{request.OwnerId}|{request.WorkspaceId}|{request.SourceRevision}"),
            Array.Empty<FineTuningEvidenceExample>(),
            0,
            new[] { warning });

    private static void ValidateRequest(FineTuningBehaviorEvidenceRequest request)
    {
        if (request == null || request.TenantId < 0 || request.OwnerId <= 0
            || string.IsNullOrWhiteSpace(request.WorkspaceId)
            || string.IsNullOrWhiteSpace(request.SourceRevision)
            || request.MaxExamples is < 1 or > 10_000)
        {
            throw new ArgumentException("Behavior evidence scope or bounds are invalid.", nameof(request));
        }
    }

    private static string Sha256(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}
