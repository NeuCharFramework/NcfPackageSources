/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningModelPublishPolicy.cs
    File description: Inference-runtime gate for Fine-Tuning Model publication

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Describes a separately deployed inference runtime; training Workers are not inference runtimes.
/// </summary>
public sealed record FineTuningInferenceRuntimeDescriptor(
    string RuntimeId,
    string Endpoint,
    string ModelId,
    string BaseModelFingerprint,
    bool Ready,
    bool TrainingOnly,
    bool SecretConfigured,
    bool TenantAllowed);

/// <summary>
/// Describes the publish decision and whether a canary gate is still required.
/// </summary>
public sealed record FineTuningModelPublishDecision(
    bool Allowed,
    bool RequiresCanary,
    string DecisionCode,
    string Reason);

/// <summary>
/// Prevents training-only artifacts from being exposed as AIModel inference routes.
/// </summary>
public sealed class FineTuningModelPublishPolicy
{
    /// <summary>
    /// Evaluates whether one approved Model Proposal can enter the publish pipeline.
    /// </summary>
    public FineTuningModelPublishDecision Evaluate(
        AIFineTuningModelProposal proposal,
        FineTuningInferenceRuntimeDescriptor? runtime,
        bool canaryConfigured)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        if (!string.Equals(proposal.ApprovalState, "Approved", StringComparison.Ordinal))
            return Denied("proposal-not-approved", "The Model Proposal is not approved.");
        if (!string.Equals(proposal.PublishState, "Draft", StringComparison.Ordinal))
            return Denied("proposal-publish-state-invalid", "Only a draft Model Proposal can be published.");
        if (!proposal.AIModelId.HasValue)
            return Denied("ai-model-draft-missing", "The Model Proposal has no hidden AIModel draft.");
        if (runtime == null)
            return Denied("inference-runtime-missing", "A separate inference runtime is required.");
        if (runtime.TrainingOnly)
            return Denied("training-worker-not-inference", "The selected runtime only trains or exports artifacts.");
        if (!runtime.Ready || !runtime.SecretConfigured || !runtime.TenantAllowed)
            return Denied("inference-runtime-not-ready", "The inference runtime is not ready for this tenant.");
        if (!string.Equals(runtime.ModelId, proposal.ModelId, StringComparison.Ordinal)
            || !string.Equals(runtime.BaseModelFingerprint, proposal.BaseModelFingerprint, StringComparison.Ordinal))
            return Denied("runtime-fingerprint-mismatch", "The runtime model does not match the approved Proposal.");
        if (!canaryConfigured)
            return Denied("canary-required", "A canary policy is required before publication.");

        return new FineTuningModelPublishDecision(
            Allowed: true,
            RequiresCanary: true,
            DecisionCode: "inference-runtime-verified",
            Reason: "The inference runtime and approved Proposal fingerprints match.");
    }

    private static FineTuningModelPublishDecision Denied(string code, string reason) =>
        new(false, false, code, reason);
}
