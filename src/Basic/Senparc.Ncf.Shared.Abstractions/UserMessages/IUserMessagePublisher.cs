/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: IUserMessagePublisher.cs
    File description: Cross-module personal message publishing contract

    Created by: Senparc - 20261229

----------------------------------------------------------------*/

using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Ncf.Shared.Abstractions.UserMessages;

/// <summary>
/// Describes one durable personal message delivered to an authenticated
/// administrator or operator.
/// </summary>
public sealed record UserMessageRequest(
    int TenantId,
    int RecipientUserId,
    string Category,
    string Subject,
    string Body,
    string? DetailUrl = null,
    string? SourceType = null,
    string? SourceId = null,
    string Severity = "info");

/// <summary>
/// Provides a cross-module boundary for publishing durable personal messages.
/// Implementations own persistence, deduplication, and delivery integration.
/// </summary>
public interface IUserMessagePublisher
{
    /// <summary>Publishes one durable personal message.</summary>
    Task PublishAsync(
        UserMessageRequest request,
        CancellationToken cancellationToken = default);
}
