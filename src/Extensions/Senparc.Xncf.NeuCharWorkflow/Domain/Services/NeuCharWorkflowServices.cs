/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharWorkflowServices.cs
    File description: domain services and business-process implementation
    -

    Created by: Senparc - 20260810

    Modified by: Senparc - 20260813
    Change description: v0.1.0-preview1 enhance workflow orchestration, replay, Webhook, and parallel execution

    Modified by: Senparc - 20260815
    Change description: v0.2.0 enhance workflow parallelism and execution control

    Modified by: Senparc - 20260822
    Change description: v0.2.0 enhance workflow function calls, task control, and replay management

    Modified by: Senparc - 20260829
    Change description: v0.3.0 add workflow analysis queries and admin-side visualization

    Modified by: Senparc - 20260913
    Change description: v0.4.0 Updated module behavior and related support.

    Modified by: Senparc - 20260915
    Change description: v0.4.0 enhance Chat trigger message persistence and recovery

    Modified by: Senparc - 20261001
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.4.4 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.4.7 Localized Workflow designer and runtime surfaces

    Modified by: Senparc - 20261127
    Change description: v0.5.0.0 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 fix: revert Senparc.AI version to 0.27.4 and enhance JSON action extraction

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Xncf.NeuCharWorkflow.ACL;
using Senparc.Xncf.NeuCharWorkflow.Domain.Models.DatabaseModel;
using WorkflowEntity = Senparc.Xncf.NeuCharWorkflow.Domain.Models.DatabaseModel.NeuCharWorkflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.NeuCharWorkflow.Domain.Services;

public sealed class NeuCharWorkflowService : WorkflowClientServiceBase<WorkflowEntity>
{
    /// <summary>
    /// Initializes the administrator-owned workflow persistence service.
    /// </summary>
    /// <param name="repository">The workflow repository.</param>
    /// <param name="serviceProvider">The dependency provider used by the base service.</param>
    public NeuCharWorkflowService(INeuCharWorkflowRepository repository, IServiceProvider serviceProvider)
        : base(repository, serviceProvider) { }

    /// <summary>
    /// Persists runtime-start fields for a workflow without rewriting the full graph.
    /// </summary>
    /// <param name="workflow">The workflow whose runtime fields were updated.</param>
    public Task SaveRuntimeStartedAsync(WorkflowEntity workflow) =>
        SaveRuntimePropertiesAsync(workflow,
            nameof(WorkflowEntity.LastRunAt),
            nameof(WorkflowEntity.NextRunAt),
            nameof(WorkflowEntity.LastUpdateTime));

    /// <summary>
    /// Persists runtime completion fields for a workflow without rewriting the full graph.
    /// </summary>
    /// <param name="workflow">The workflow whose completion fields were updated.</param>
    public Task SaveRuntimeCompletedAsync(WorkflowEntity workflow) =>
        SaveRuntimePropertiesAsync(workflow,
            nameof(WorkflowEntity.LastSucceeded),
            nameof(WorkflowEntity.LastError),
            nameof(WorkflowEntity.LastUpdateTime));

    /// <summary>
    /// Returns the administrator-owned workflow ID/name map ordered by identifier.
    /// </summary>
    /// <param name="adminUserId">The workflow owner identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns>A workflow ID/name map.</returns>
    public async Task<IReadOnlyDictionary<int, string>> GetNameMapAsync(
        int adminUserId,
        CancellationToken cancellationToken = default)
    {
        return await RepositoryBase.GeAll(z => z.Id, OrderingType.Ascending)
            .AsNoTracking()
            .Where(z => z.AdminUserId == adminUserId)
            .Select(z => new { z.Id, z.Name })
            .ToDictionaryAsync(z => z.Id, z => z.Name, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Persists selected runtime properties after validating the workflow entity.
    /// </summary>
    /// <param name="workflow">The workflow entity to update.</param>
    /// <param name="propertyNames">The property names to persist.</param>
    /// <returns>A task representing the partial persistence operation.</returns>
    private Task SaveRuntimePropertiesAsync(WorkflowEntity workflow, params string[] propertyNames)
    {
        ArgumentNullException.ThrowIfNull(workflow);

        return RepositoryBase.SavePropertiesAsync(workflow, propertyNames);
    }
}

public sealed class NeuCharWorkflowDraftService : WorkflowClientServiceBase<NeuCharWorkflowDraft>
{
    public NeuCharWorkflowDraftService(
        INeuCharWorkflowDraftRepository repository,
        IServiceProvider serviceProvider)
        : base(repository, serviceProvider) { }

    /// <summary>
    /// Returns the newest non-expired draft for the server-bound tenant, owner, and Workflow.
    /// </summary>
    public async Task<NeuCharWorkflowDraft?> GetLatestAsync(
        int tenantId,
        int adminUserId,
        int? workflowId,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var drafts = await GetFullListAsync(
                draft => draft.TenantId == tenantId
                    && draft.AdminUserId == adminUserId
                    && draft.WorkflowId == workflowId
                    && !draft.IsDeleted
                    && draft.ExpiresAt > nowUtc,
                draft => draft.DraftRevision,
                OrderingType.Descending)
            .ConfigureAwait(false);
        return drafts.FirstOrDefault();
    }

    /// <summary>
    /// Loads one non-expired draft by its server-generated identifier and owner scope.
    /// </summary>
    public Task<NeuCharWorkflowDraft?> GetByIdAsync(
        int tenantId,
        int adminUserId,
        int draftId,
        DateTime nowUtc,
        CancellationToken cancellationToken = default) =>
        GetObjectAsync(draft =>
            draft.Id == draftId
            && draft.TenantId == tenantId
            && draft.AdminUserId == adminUserId
            && !draft.IsDeleted
            && draft.ExpiresAt > nowUtc);
}

public sealed class NeuCharWorkflowVersionService : WorkflowClientServiceBase<NeuCharWorkflowVersion>
{
    /// <summary>
    /// Initializes the workflow-version persistence service.
    /// </summary>
    /// <param name="repository">The workflow-version repository.</param>
    /// <param name="serviceProvider">The dependency provider used by the base service.</param>
    public NeuCharWorkflowVersionService(INeuCharWorkflowVersionRepository repository, IServiceProvider serviceProvider)
        : base(repository, serviceProvider) { }
}

public sealed class NeuCharWorkflowExecutionLogService : WorkflowClientServiceBase<NeuCharWorkflowExecutionLog>
{
    /// <summary>
    /// Initializes the workflow execution-log persistence service.
    /// </summary>
    /// <param name="repository">The execution-log repository.</param>
    /// <param name="serviceProvider">The dependency provider used by the base service.</param>
    public NeuCharWorkflowExecutionLogService(INeuCharWorkflowExecutionLogRepository repository, IServiceProvider serviceProvider)
        : base(repository, serviceProvider) { }

    /// <summary>
    /// Retrieves the newest execution log containing a replay snapshot.
    /// </summary>
    /// <param name="workflowId">The workflow identifier.</param>
    /// <returns>The latest replayable log, or <see langword="null"/>.</returns>
    public async Task<NeuCharWorkflowExecutionLog?> GetLatestReplaySnapshotAsync(int workflowId)
    {
        var logs = await GetFullListAsync(
            log => log.WorkflowId == workflowId,
            log => log.StartedAt,
            OrderingType.Descending).ConfigureAwait(false);
        return logs.FirstOrDefault(log => !string.IsNullOrWhiteSpace(log.ReplaySnapshotJson));
    }

    /// <summary>
    /// Retrieves up to twenty recent successful execution logs for a workflow.
    /// </summary>
    /// <param name="workflowId">The workflow identifier.</param>
    /// <returns>Recent completed execution logs.</returns>
    public async Task<IReadOnlyList<NeuCharWorkflowExecutionLog>> GetRecentCompletedAsync(int workflowId)
    {
        var logs = await GetObjectListAsync(
            1,
            20,
            log => log.WorkflowId == workflowId && log.Succeeded == true,
            log => log.StartedAt,
            OrderingType.Descending).ConfigureAwait(false);
        return logs.ToList();
    }

    /// <summary>
    /// Retrieves serialized replay-event payloads from recent successful workflow executions.
    /// </summary>
    /// <param name="workflowId">The workflow identifier.</param>
    /// <param name="maxLogs">Maximum number of logs to inspect.</param>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns>Serialized replay-event lists.</returns>
    public async Task<IReadOnlyList<string>> GetRecentCompletedReplayEventsAsync(
        int workflowId,
        int maxLogs = 5,
        CancellationToken cancellationToken = default)
    {
        if (workflowId <= 0 || maxLogs <= 0)
        {
            return Array.Empty<string>();
        }

        return await RepositoryBase.GeAll(z => z.StartedAt, OrderingType.Descending)
            .AsNoTracking()
            .Where(z => z.WorkflowId == workflowId &&
                        z.Succeeded == true &&
                        z.ReplayEventsJson != null &&
                        z.ReplayEventsJson != string.Empty)
            .OrderByDescending(z => z.StartedAt)
            .Take(maxLogs)
            .Select(z => z.ReplayEventsJson!)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Retrieves a paged, filtered execution-log summary for workflow task lists.
    /// </summary>
    /// <param name="workflowIds">Workflow identifiers visible to the caller.</param>
    /// <param name="beforeExecutionLogId">Optional descending pagination cursor.</param>
    /// <param name="pageSize">Maximum number of summaries.</param>
    /// <param name="statusFilter">Optional running/success/failed filter.</param>
    /// <param name="fromUtc">Optional inclusive start time.</param>
    /// <param name="toUtc">Optional exclusive end time.</param>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns>Task log summaries ordered newest first.</returns>
    public async Task<IReadOnlyList<NeuCharWorkflowTaskLogSummary>> GetTaskPageAsync(
        IReadOnlyCollection<int> workflowIds,
        int? beforeExecutionLogId,
        int pageSize,
        string? statusFilter = null,
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (workflowIds == null || workflowIds.Count == 0 || pageSize <= 0)
        {
            return Array.Empty<NeuCharWorkflowTaskLogSummary>();
        }

        var ids = workflowIds.Distinct().ToList();
        var query = RepositoryBase.GeAll(z => z.Id, OrderingType.Descending)
            .AsNoTracking()
            .Where(z => ids.Contains(z.WorkflowId));
        if (fromUtc.HasValue)
        {
            query = query.Where(z => z.StartedAt >= fromUtc.Value);
        }
        if (toUtc.HasValue)
        {
            query = query.Where(z => z.StartedAt < toUtc.Value);
        }
        if (string.Equals(statusFilter, "running", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(z => z.FinishedAt == null);
        }
        else if (string.Equals(statusFilter, "success", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(z => z.FinishedAt != null && z.Succeeded == true);
        }
        else if (string.Equals(statusFilter, "failed", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(z => z.FinishedAt != null && z.Succeeded != true);
        }
        if (beforeExecutionLogId.HasValue && beforeExecutionLogId.Value > 0)
        {
            query = query.Where(z => z.Id < beforeExecutionLogId.Value);
        }

        return await query
            .OrderByDescending(z => z.Id)
            .Take(pageSize)
            .Select(z => new NeuCharWorkflowTaskLogSummary(
                z.Id,
                z.WorkflowId,
                z.WorkflowName,
                z.CorrelationId,
                z.StartedAt,
                z.FinishedAt,
                z.Succeeded,
                z.ResultSummary,
                z.Error,
                z.ReplaySnapshotHash != null &&
                z.ReplayEventsJson != null))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Retrieves lightweight task-summary rows for workflow analytics.
    /// </summary>
    /// <param name="workflowIds">Workflow identifiers visible to the caller.</param>
    /// <param name="fromUtc">Optional inclusive start time.</param>
    /// <param name="toUtc">Optional exclusive end time.</param>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns>Task summary source rows.</returns>
    public async Task<IReadOnlyList<NeuCharWorkflowTaskSummarySource>> GetTaskSummaryAsync(
        IReadOnlyCollection<int> workflowIds,
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (workflowIds == null || workflowIds.Count == 0)
        {
            return Array.Empty<NeuCharWorkflowTaskSummarySource>();
        }

        var ids = workflowIds.Distinct().ToList();
        var query = RepositoryBase.GeAll(z => z.Id, OrderingType.Ascending)
            .AsNoTracking()
            .Where(z => ids.Contains(z.WorkflowId));
        if (fromUtc.HasValue)
        {
            query = query.Where(z => z.StartedAt >= fromUtc.Value);
        }
        if (toUtc.HasValue)
        {
            query = query.Where(z => z.StartedAt < toUtc.Value);
        }

        return await query
            .Select(z => new NeuCharWorkflowTaskSummarySource(
                z.Id,
                z.WorkflowId,
                z.CorrelationId,
                z.StartedAt,
                z.FinishedAt,
                z.Succeeded))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Retrieves the fields needed by analytics, excluding large replay snapshots.
    /// </summary>
    /// <param name="workflowIds">Workflow identifiers visible to the caller.</param>
    /// <param name="statusFilter">Optional running/success/failed filter.</param>
    /// <param name="fromUtc">Optional inclusive start time.</param>
    /// <param name="toUtc">Optional exclusive end time.</param>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns>Analytics log rows.</returns>
    public async Task<IReadOnlyList<NeuCharWorkflowAnalyticsLog>> GetAnalyticsLogsAsync(
        IReadOnlyCollection<int> workflowIds,
        string? statusFilter = null,
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (workflowIds == null || workflowIds.Count == 0)
        {
            return Array.Empty<NeuCharWorkflowAnalyticsLog>();
        }

        var ids = workflowIds.Distinct().ToList();
        var query = RepositoryBase.GeAll(z => z.StartedAt, OrderingType.Descending)
            .AsNoTracking()
            .Where(z => ids.Contains(z.WorkflowId));
        if (fromUtc.HasValue)
        {
            query = query.Where(z => z.StartedAt >= fromUtc.Value);
        }
        if (toUtc.HasValue)
        {
            query = query.Where(z => z.StartedAt < toUtc.Value);
        }
        if (string.Equals(statusFilter, "running", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(z => z.FinishedAt == null);
        }
        else if (string.Equals(statusFilter, "success", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(z => z.FinishedAt != null && z.Succeeded == true);
        }
        else if (string.Equals(statusFilter, "failed", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(z => z.FinishedAt != null && z.Succeeded != true);
        }

        // Keep only fields needed by analytics. ReplaySnapshotJson is intentionally excluded.
        return await query
            .OrderByDescending(z => z.StartedAt)
            .Select(z => new NeuCharWorkflowAnalyticsLog(
                z.Id,
                z.WorkflowId,
                z.WorkflowName,
                z.CorrelationId,
                z.StartedAt,
                z.FinishedAt,
                z.Succeeded,
                z.ResultSummary,
                z.Error,
                z.ReplaySnapshotHash,
                z.ReplayEventsJson))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Counts unfinished execution logs for a workflow.
    /// </summary>
    /// <param name="workflowId">The workflow identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the database query.</param>
    /// <returns>The number of execution logs without a completion timestamp.</returns>
    public Task<int> GetUnfinishedCountAsync(
        int workflowId,
        CancellationToken cancellationToken = default)
    {
        if (workflowId <= 0)
        {
            return Task.FromResult(0);
        }

        return RepositoryBase.GeAll(z => z.Id, OrderingType.Ascending)
            .AsNoTracking()
            .CountAsync(
                z => z.WorkflowId == workflowId && z.FinishedAt == null,
                cancellationToken);
    }

    /// <summary>
    /// Finds the newest unfinished execution associated with a workflow run identifier.
    /// </summary>
    /// <param name="runId">The run identifier embedded in the execution correlation key.</param>
    /// <param name="cancellationToken">Token used to cancel the database query.</param>
    /// <returns>The unfinished execution log, or <see langword="null"/> when none exists.</returns>
    public async Task<NeuCharWorkflowExecutionLog?> GetUnfinishedByRunIdAsync(
        Guid runId,
        CancellationToken cancellationToken = default)
    {
        if (runId == Guid.Empty)
        {
            return null;
        }

        var suffix = $"-run-{runId:N}";
        return await RepositoryBase.GeAll(z => z.Id, OrderingType.Descending)
            .Where(z => z.FinishedAt == null && z.CorrelationId.EndsWith(suffix))
            .OrderByDescending(z => z.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Loads an unfinished execution log by its database identifier.
    /// </summary>
    /// <param name="executionLogId">The execution-log identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the database query.</param>
    /// <returns>The unfinished execution log, or <see langword="null"/> when none exists.</returns>
    public Task<NeuCharWorkflowExecutionLog?> GetUnfinishedByIdAsync(
        int executionLogId,
        CancellationToken cancellationToken = default)
    {
        if (executionLogId <= 0)
        {
            return Task.FromResult<NeuCharWorkflowExecutionLog?>(null);
        }

        return RepositoryBase.GeAll(z => z.Id, OrderingType.Ascending)
            .FirstOrDefaultAsync(
                z => z.Id == executionLogId && z.FinishedAt == null,
                cancellationToken);
    }

    /// <summary>
    /// Finds the newest execution log containing the requested replay snapshot hash.
    /// </summary>
    /// <param name="workflowId">The workflow identifier.</param>
    /// <param name="snapshotHash">The exact persisted snapshot hash.</param>
    /// <returns>The matching execution log, or <see langword="null"/> when absent.</returns>
    public async Task<NeuCharWorkflowExecutionLog?> GetReplaySnapshotAsync(int workflowId, string snapshotHash)
    {
        if (string.IsNullOrWhiteSpace(snapshotHash))
        {
            return null;
        }

        var logs = await GetFullListAsync(
            log => log.WorkflowId == workflowId,
            log => log.StartedAt,
            OrderingType.Descending).ConfigureAwait(false);
        return logs.FirstOrDefault(log =>
            string.Equals(log.ReplaySnapshotHash, snapshotHash, StringComparison.Ordinal) &&
            !string.IsNullOrWhiteSpace(log.ReplaySnapshotJson));
    }
}

/// <summary>
/// Persists and cleans up workflow chat messages with bounded participant history.
/// </summary>
public sealed class NeuCharWorkflowChatMessageService : WorkflowClientServiceBase<NeuCharWorkflowChatMessage>
{
    /// <summary>
    /// Loads the bounded chronological chat history for one workflow participant.
    /// </summary>
    /// <param name="workflowId">The workflow identifier.</param>
    /// <param name="participantKeyHash">The hashed participant key.</param>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns>Messages in chronological order, or an empty list for invalid input.</returns>
    public const int RetentionDays = 30;
    /// <summary>
    /// Deletes all chat messages belonging to one workflow participant.
    /// </summary>
    /// <param name="workflowId">The workflow identifier.</param>
    /// <param name="participantKeyHash">The hashed participant key.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public const int MaxHistoryCount = 200;

    /// <summary>
    /// Initializes the workflow chat-message persistence service.
    /// </summary>
    /// <param name="repository">The chat-message repository.</param>
    /// <param name="serviceProvider">The dependency provider used by the base service.</param>
    public NeuCharWorkflowChatMessageService(
        INeuCharWorkflowChatMessageRepository repository,
        IServiceProvider serviceProvider)
        : base(repository, serviceProvider) { }

    /// <summary>
    /// Loads the bounded chronological chat history for one workflow participant.
    /// </summary>
    /// <param name="workflowId">The workflow identifier.</param>
    /// <param name="participantKeyHash">The hashed participant key.</param>
    /// <param name="cancellationToken">Token used to cancel the query.</param>
    /// <returns>Messages in chronological order, or an empty list for invalid input.</returns>
    public async Task<IReadOnlyList<NeuCharWorkflowChatMessage>> GetHistoryAsync(
        int workflowId,
        string participantKeyHash,
        CancellationToken cancellationToken = default)
    {
        if (workflowId <= 0 || string.IsNullOrWhiteSpace(participantKeyHash))
        {
            return Array.Empty<NeuCharWorkflowChatMessage>();
        }
        var messages = await GetObjectListAsync(
            1,
            MaxHistoryCount,
            z => z.WorkflowId == workflowId && z.ParticipantKeyHash == participantKeyHash,
            z => z.Id,
            OrderingType.Descending).ConfigureAwait(false);
        return messages
            .OrderBy(z => z.Id)
            .Take(MaxHistoryCount)
            .ToList();
    }

    /// <summary>
    /// Deletes all persisted chat messages belonging to one workflow participant.
    /// </summary>
    /// <param name="workflowId">The workflow identifier.</param>
    /// <param name="participantKeyHash">The hashed participant key.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task DeleteByParticipantAsync(int workflowId, string participantKeyHash, CancellationToken cancellationToken = default)
    {
        if (workflowId <= 0 || string.IsNullOrWhiteSpace(participantKeyHash))
        {
            return;
        }
        var messages = await GetFullListAsync(
            z => z.WorkflowId == workflowId && z.ParticipantKeyHash == participantKeyHash,
            z => z.Id,
            OrderingType.Ascending).ConfigureAwait(false);
        foreach (var message in messages)
        {
            await DeleteObjectAsync(message).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Deletes all persisted chat messages belonging to one workflow.
    /// </summary>
    /// <param name="workflowId">The workflow identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public async Task DeleteByWorkflowAsync(int workflowId, CancellationToken cancellationToken = default)
    {
        if (workflowId <= 0)
        {
            return;
        }
        var messages = await GetFullListAsync(
            z => z.WorkflowId == workflowId,
            z => z.Id,
            OrderingType.Ascending).ConfigureAwait(false);
        foreach (var message in messages)
        {
            await DeleteObjectAsync(message).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Deletes chat messages older than the supplied cutoff, bounded by the requested cap.
    /// </summary>
    /// <param name="cutoff">The exclusive age cutoff for retained messages.</param>
    /// <param name="cap">The maximum number of messages to delete.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The number of deleted messages.</returns>
    public async Task<int> DeleteExpiredAsync(DateTime cutoff, int cap = 1000, CancellationToken cancellationToken = default)
    {
        var expired = await GetFullListAsync(
            z => z.AddTime < cutoff,
            z => z.Id,
            OrderingType.Ascending).ConfigureAwait(false);
        var count = 0;
        foreach (var message in expired.Take(cap))
        {
            await DeleteObjectAsync(message).ConfigureAwait(false);
            count++;
        }
        return count;
    }
}

public sealed record NeuCharWorkflowTaskLogSummary(
    int Id,
    int WorkflowId,
    string WorkflowName,
    string CorrelationId,
    DateTime StartedAt,
    DateTime? FinishedAt,
    bool? Succeeded,
    string? ResultSummary,
    string? Error,
    bool ReplayAvailable);

public sealed record NeuCharWorkflowTaskSummarySource(
    int Id,
    int WorkflowId,
    string CorrelationId,
    DateTime StartedAt,
    DateTime? FinishedAt,
    bool? Succeeded);

public sealed record NeuCharWorkflowAnalyticsLog(
    int Id,
    int WorkflowId,
    string WorkflowName,
    string CorrelationId,
    DateTime StartedAt,
    DateTime? FinishedAt,
    bool? Succeeded,
    string? ResultSummary,
    string? Error,
    string? ReplaySnapshotHash,
    string? ReplayEventsJson);
