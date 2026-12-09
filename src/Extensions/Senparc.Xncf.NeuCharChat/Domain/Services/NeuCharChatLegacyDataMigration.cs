/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatLegacyDataMigration.cs
    File description: Senparc.Xncf.NeuCharChat.Domain.Services related implementation

    Created by: Senparc - 20261128

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261206
    Change description: v1.1.0-preview.6 update workspace attachment limits and localize vision controls

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.NeuCharChat.Domain.Services;

/// <summary>
/// Copies legacy AdminChat rows into NeuCharChat-owned tables without requiring the
/// host Admin DbContext to keep the old entities registered.
/// </summary>
public static class NeuCharChatLegacyDataMigration
{
    private static readonly IReadOnlyList<TableMap> Tables =
    [
        new(
            "AdminChatMemoryState",
            "NeuCharChatMemoryState",
            ["Id", "UserId", "Revision", "Payload", "Flag", "AddTime", "LastUpdateTime", "TenantId", "AdminRemark", "Remark"],
            ["TenantId", "UserId"]),
        new(
            "AdminChatSession",
            "NeuCharChatSession",
            ["Id", "Title", "UserId", "Status", "LastMessageTime", "WorkspaceId", "WorkspaceWriteEnabled", "WorkspaceCliEnabled", "SortOrder", "HasUnread", "Flag", "AddTime", "LastUpdateTime", "TenantId", "AdminRemark", "Remark"],
            []),
        new(
            "AdminChatTrajectory",
            "NeuCharChatTrajectory",
            ["Id", "SessionId", "UserId", "ParentTrajectoryId", "ForkFromSequence", "Title", "Mode", "Status", "StartedAt", "FinishedAt", "LastSequence", "ModelIdentifier", "SessionStateJson", "LastError", "Flag", "AddTime", "LastUpdateTime", "TenantId", "AdminRemark", "Remark"],
            []),
        new(
            "AdminChatTrajectoryEvent",
            "NeuCharChatTrajectoryEvent",
            ["Id", "TrajectoryId", "Sequence", "EventType", "Source", "Name", "Content", "PayloadJson", "OccurredAt", "CorrelationId", "IsReplayable", "Flag", "AddTime", "LastUpdateTime", "TenantId", "AdminRemark", "Remark"],
            ["TrajectoryId", "Sequence"]),
        new(
            "AdminChatMessage",
            "NeuCharChatMessage",
            ["Id", "SessionId", "RoleType", "Content", "AttachmentsJson", "PromptReferencesJson", "Sequence", "UserFeedback", "ModelIdentifier", "TrajectoryId", "TrajectorySequence", "Flag", "AddTime", "LastUpdateTime", "TenantId", "AdminRemark", "Remark"],
            []),
        new(
            "AdminChatSessionModule",
            "NeuCharChatSessionModule",
            ["Id", "SessionId", "XncfModuleUid", "ModuleName", "ModuleVersion", "AddedTime", "Flag", "AddTime", "LastUpdateTime", "TenantId", "AdminRemark", "Remark"],
            []),
        new(
            "AdminChatSessionWorkflow",
            "NeuCharChatSessionWorkflow",
            ["Id", "SessionId", "WorkflowId", "WorkflowName", "WorkflowDescription", "AddedTime", "Flag", "AddTime", "LastUpdateTime", "TenantId", "AdminRemark", "Remark"],
            ["SessionId", "WorkflowId"])
    ];

    public static async Task TryMigrateAsync(
        DbContext db,
        ILogger logger = null,
        CancellationToken cancellationToken = default)
    {
        if (db == null)
        {
            return;
        }

        var connection = db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);
        var providerName = db.Database.ProviderName ?? string.Empty;
        var quote = providerName.Contains("SqlServer", StringComparison.OrdinalIgnoreCase)
            ? ("[", "]")
            : providerName.Contains("MySql", StringComparison.OrdinalIgnoreCase)
                ? ("`", "`")
                : ("\"", "\"");

        foreach (var table in Tables)
        {
            if (!await TableExistsAsync(connection, transaction, "ADMIN_" + table.Source, quote, cancellationToken)
                .ConfigureAwait(false))
            {
                continue;
            }

            var source = Quote(quote, "ADMIN_" + table.Source);
            var destination = Quote(quote, "NEUCHARCHAT_" + table.Target);
            var columns = string.Join(", ", table.Columns.Select(column => Quote(quote, column)));
            var conflictPredicate = $"new_rows.{Quote(quote, "Id")} = old_rows.{Quote(quote, "Id")}";
            if (table.ConflictColumns.Count > 0)
            {
                var compositeKeyPredicate = string.Join(" AND ", table.ConflictColumns.Select(column =>
                    $"new_rows.{Quote(quote, column)} = old_rows.{Quote(quote, column)}"));
                conflictPredicate += $" OR ({compositeKeyPredicate})";
            }

            var statement = $"""
                INSERT INTO {destination} ({columns})
                SELECT {columns}
                FROM {source} old_rows
                WHERE NOT EXISTS (
                    SELECT 1 FROM {destination} new_rows
                    WHERE {conflictPredicate});
                """;

            if (providerName.Contains("SqlServer", StringComparison.OrdinalIgnoreCase))
            {
                await ExecuteAsync(connection, transaction,
                    $"SET IDENTITY_INSERT {destination} ON;", cancellationToken);
            }

            try
            {
                await ExecuteAsync(connection, transaction, statement, cancellationToken);
            }
            finally
            {
                if (providerName.Contains("SqlServer", StringComparison.OrdinalIgnoreCase))
                {
                    await ExecuteAsync(connection, transaction,
                        $"SET IDENTITY_INSERT {destination} OFF;", cancellationToken);
                }
            }

            logger?.LogInformation(
                "NeuCharChat legacy data migration copied {SourceTable} into {TargetTable}.",
                "ADMIN_" + table.Source,
                "NEUCHARCHAT_" + table.Target);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<bool> TableExistsAsync(
        DbConnection connection,
        DbTransaction transaction,
        string tableName,
        (string Open, string Close) quote,
        CancellationToken cancellationToken)
    {
        try
        {
            await ExecuteAsync(
                connection,
                transaction,
                $"SELECT 1 FROM {Quote(quote, tableName)} WHERE 1 = 0;",
                cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbException)
        {
            return false;
        }
    }

    private static async Task ExecuteAsync(
        DbConnection connection,
        DbTransaction transaction,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static string Quote((string Open, string Close) quote, string identifier) =>
        quote.Open + identifier.Replace(quote.Close, quote.Close + quote.Close, StringComparison.Ordinal) + quote.Close;

    private sealed record TableMap(
        string Source,
        string Target,
        IReadOnlyList<string> Columns,
        IReadOnlyList<string> ConflictColumns);
}
