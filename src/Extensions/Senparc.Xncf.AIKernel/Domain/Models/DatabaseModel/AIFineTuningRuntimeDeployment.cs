/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AIFineTuningRuntimeDeployment.cs
    File description: Durable independent inference Runtime registry state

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
using Senparc.Xncf.AIKernel.Domain.Services;

namespace Senparc.Xncf.AIKernel.Models;

/// <summary>
/// Stores non-secret Runtime deployment state shared by NCF instances.
/// </summary>
[Table(Register.DATABASE_PREFIX + nameof(AIFineTuningRuntimeDeployment))]
[Serializable]
public sealed class AIFineTuningRuntimeDeployment : EntityBase<int>
{
    [Required]
    public int ModelProposalId { get; private set; }

    [Required]
    public int OwnerId { get; private set; }

    [Required, MaxLength(64)]
    public string RuntimeAlias { get; private set; } = "";

    [Required, MaxLength(128)]
    public string RuntimeId { get; private set; } = "";

    [Required, MaxLength(128)]
    public string ModelId { get; private set; } = "";

    [Required, MaxLength(64)]
    public string BaseModelFingerprint { get; private set; } = "";

    [Required, MaxLength(250)]
    public string Endpoint { get; private set; } = "";

    [Required, MaxLength(32)]
    public string State { get; private set; } = "Probed";

    [Required]
    public DateTime LastProbeUtc { get; private set; }

    public DateTime? LastCanaryUtc { get; private set; }
    public DateTime? PublishedUtc { get; private set; }
    public DateTime? RolledBackUtc { get; private set; }

    [MaxLength(2000)]
    public string LastErrorCode { get; private set; } = "";

    [MaxLength(128)]
    public string LeaseToken { get; private set; } = "";

    public DateTime? LeaseExpiresUtc { get; private set; }

    private AIFineTuningRuntimeDeployment()
    {
    }

    public AIFineTuningRuntimeDeployment(
        int modelProposalId,
        int tenantId,
        int ownerId,
        string runtimeAlias,
        FineTuningInferenceRuntimeDescriptor runtime)
    {
        ModelProposalId = modelProposalId;
        TenantId = tenantId;
        OwnerId = ownerId;
        RuntimeAlias = runtimeAlias;
        RuntimeId = runtime.RuntimeId;
        ModelId = runtime.ModelId;
        BaseModelFingerprint = runtime.BaseModelFingerprint;
        Endpoint = runtime.Endpoint;
        LastProbeUtc = DateTime.UtcNow;
    }

    public void RecordCanary(bool succeeded, string errorCode = "")
    {
        ClearLease();
        State = succeeded ? "CanaryPassed" : "CanaryFailed";
        LastCanaryUtc = DateTime.UtcNow;
        LastErrorCode = NormalizeError(errorCode);
    }

    public void RefreshProbe(FineTuningInferenceRuntimeDescriptor runtime)
    {
        RuntimeId = runtime.RuntimeId;
        ModelId = runtime.ModelId;
        BaseModelFingerprint = runtime.BaseModelFingerprint;
        Endpoint = runtime.Endpoint;
        LastProbeUtc = DateTime.UtcNow;
        State = "Probed";
        LastErrorCode = "";
    }

    public void MarkPublished()
    {
        ClearLease();
        State = "Published";
        PublishedUtc = DateTime.UtcNow;
        LastErrorCode = "";
    }

    public void MarkRolledBack(string errorCode = "")
    {
        ClearLease();
        State = "RolledBack";
        RolledBackUtc = DateTime.UtcNow;
        LastErrorCode = NormalizeError(errorCode);
    }

    public void ExpireLease()
    {
        if (LeaseExpiresUtc <= DateTime.UtcNow)
        {
            ClearLease();
            State = "LeaseExpired";
            LastErrorCode = "lease-expired";
        }
    }

    public void MarkReconciliationRequired(string errorCode)
    {
        ClearLease();
        State = "ReconciliationRequired";
        LastErrorCode = NormalizeError(errorCode);
    }

    private static string NormalizeError(string errorCode) =>
        string.IsNullOrWhiteSpace(errorCode)
            ? ""
            : errorCode.Length > 2000 ? errorCode[..2000] : errorCode;

    public bool HasActiveLease(string leaseToken, DateTime nowUtc) =>
        !string.IsNullOrWhiteSpace(leaseToken)
        && string.Equals(LeaseToken, leaseToken, StringComparison.Ordinal)
        && LeaseExpiresUtc > nowUtc;

    private void ClearLease()
    {
        LeaseToken = "";
        LeaseExpiresUtc = null;
    }
}
