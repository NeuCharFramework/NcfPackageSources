/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: AdminInboxMessage.cs
    File description: Durable personal inbox message

    Created by: Senparc - 20261229

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Areas.Admin.Domain.Models.DatabaseModel;

/// <summary>
/// Stores one tenant-scoped durable personal message for an administrator.
/// NeuBell may expose unread rows, while this entity remains the historical record.
/// </summary>
[Table(Register.DATABASE_PREFIX + nameof(AdminInboxMessage))]
public sealed class AdminInboxMessage : EntityBase<int>
{
    [Required]
    public int RecipientAdminUserId { get; private set; }

    [Required, MaxLength(80)]
    public string Category { get; private set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Subject { get; private set; } = string.Empty;

    [Required]
    public string Body { get; private set; } = string.Empty;

    [MaxLength(1000)]
    public string? DetailUrl { get; private set; }

    [MaxLength(80)]
    public string? SourceType { get; private set; }

    [MaxLength(200)]
    public string? SourceId { get; private set; }

    [Required, MaxLength(20)]
    public string Severity { get; private set; } = "info";

    public bool IsRead { get; private set; }

    public DateTime? ReadAt { get; private set; }

    private AdminInboxMessage()
    {
    }

    public AdminInboxMessage(
        int tenantId,
        int recipientAdminUserId,
        string category,
        string subject,
        string body,
        string? detailUrl,
        string? sourceType,
        string? sourceId,
        string severity)
    {
        if (recipientAdminUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(recipientAdminUserId));
        }

        TenantId = tenantId;
        RecipientAdminUserId = recipientAdminUserId;
        Category = NormalizeRequired(category, nameof(category), 80);
        Subject = NormalizeRequired(subject, nameof(subject), 200);
        Body = NormalizeRequired(body, nameof(body), 20_000);
        DetailUrl = NormalizeOptional(detailUrl, 1000);
        SourceType = NormalizeOptional(sourceType, 80);
        SourceId = NormalizeOptional(sourceId, 200);
        Severity = NormalizeSeverity(severity);
        IsRead = false;
    }

    /// <summary>Marks this message as read without deleting its history.</summary>
    public void MarkRead()
    {
        if (IsRead)
        {
            return;
        }

        IsRead = true;
        ReadAt = DateTime.UtcNow;
        SetUpdateTime();
    }

    private static string NormalizeRequired(string value, string parameterName, int maxLength)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("A message value is required.", parameterName);
        }

        return normalized.Length <= maxLength
            ? normalized
            : normalized[..maxLength];
    }

    private static string? NormalizeOptional(string? value, int maxLength)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return null;
        }

        return normalized.Length <= maxLength
            ? normalized
            : normalized[..maxLength];
    }

    private static string NormalizeSeverity(string? severity) =>
        severity?.Trim().ToLowerInvariant() switch
        {
            "success" => "success",
            "warning" => "warning",
            "danger" or "error" => "danger",
            _ => "info"
        };
}
