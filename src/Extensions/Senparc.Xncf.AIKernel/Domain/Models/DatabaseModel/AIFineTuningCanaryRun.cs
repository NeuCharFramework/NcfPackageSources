/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AIFineTuningCanaryRun.cs
    File description: Durable Fine-Tuning inference Canary evidence

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Senparc.Ncf.Core.Models;

namespace Senparc.Xncf.AIKernel.Models;

/// <summary>
/// Stores bounded Canary evidence for one Model Proposal and inference Runtime.
/// </summary>
[Table(Register.DATABASE_PREFIX + nameof(AIFineTuningCanaryRun))]
[Serializable]
public sealed class AIFineTuningCanaryRun : EntityBase<int>
{
    [Required]
    public int ModelProposalId { get; private set; }

    [Required]
    public int OwnerId { get; private set; }

    [Required, MaxLength(128)]
    public string RuntimeId { get; private set; }

    [Required, MaxLength(128)]
    public string ModelId { get; private set; }

    [Required, MaxLength(64)]
    public string BaseModelFingerprint { get; private set; }

    [Required, MaxLength(32)]
    public string State { get; private set; }

    [Required]
    public DateTime StartedUtc { get; private set; }

    public DateTime? FinishedUtc { get; private set; }

    [Required]
    public int RequestCount { get; private set; }

    [Required]
    public int SuccessCount { get; private set; }

    [Required]
    public int FailureCount { get; private set; }

    [Required]
    public int MaxResponseMilliseconds { get; private set; }

    [MaxLength(2000)]
    public string ErrorCode { get; private set; } = "";

    [MaxLength(4000)]
    public string EvidenceJson { get; private set; } = "{}";

    private AIFineTuningCanaryRun()
    {
    }

    /// <summary>
    /// Starts a bounded Canary record.
    /// </summary>
    public AIFineTuningCanaryRun(
        int modelProposalId,
        int tenantId,
        int ownerId,
        string runtimeId,
        string modelId,
        string baseModelFingerprint,
        DateTime startedUtc,
        string evidenceJson = "{}")
    {
        ModelProposalId = modelProposalId;
        TenantId = tenantId;
        OwnerId = ownerId;
        RuntimeId = runtimeId;
        ModelId = modelId;
        BaseModelFingerprint = baseModelFingerprint;
        State = "Running";
        StartedUtc = startedUtc;
        EvidenceJson = evidenceJson;
    }

    /// <summary>
    /// Completes the Canary with bounded counters and optional error code.
    /// </summary>
    public void Complete(
        bool succeeded,
        int requestCount,
        int successCount,
        int failureCount,
        int maxResponseMilliseconds,
        DateTime finishedUtc,
        string errorCode = "")
    {
        if (requestCount < 0 || successCount < 0 || failureCount < 0 || maxResponseMilliseconds < 0)
            throw new ArgumentOutOfRangeException(nameof(requestCount));

        State = succeeded ? "Succeeded" : "Failed";
        RequestCount = requestCount;
        SuccessCount = successCount;
        FailureCount = failureCount;
        MaxResponseMilliseconds = maxResponseMilliseconds;
        ErrorCode = string.IsNullOrWhiteSpace(errorCode)
            ? ""
            : errorCode.Length > 2000 ? errorCode[..2000] : errorCode;
        FinishedUtc = finishedUtc;
    }
}
