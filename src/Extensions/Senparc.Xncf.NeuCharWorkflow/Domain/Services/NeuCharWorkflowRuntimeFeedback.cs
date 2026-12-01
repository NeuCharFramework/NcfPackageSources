/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharWorkflowRuntimeFeedback.cs
    File description: Safe mapping from Workflow runtime failures to Loop feedback

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using Senparc.Ncf.Shared.Abstractions.Looping;
using System;

namespace Senparc.Xncf.NeuCharWorkflow.Domain.Services;

/// <summary>
/// Converts a Workflow failure into a bounded feedback record without copying
/// provider messages, user input, or other potentially sensitive content.
/// </summary>
public static class NeuCharWorkflowRuntimeFeedback
{
    /// <summary>
    /// Creates a proposal-producing feedback record for a failed Workflow run.
    /// </summary>
    /// <param name="tenantId">The trusted tenant owning the Workflow.</param>
    /// <param name="ownerId">The trusted administrator owning the Workflow.</param>
    /// <param name="workflowId">The Workflow identifier.</param>
    /// <param name="runId">The run correlation identifier.</param>
    /// <param name="error">The untrusted runtime error used only for safe classification.</param>
    /// <returns>A bounded feedback record, or <see langword="null"/> for invalid scope.</returns>
    public static LoopFeedbackRecord? CreateFailure(
        int tenantId,
        int ownerId,
        int workflowId,
        Guid runId,
        string? error)
    {
        if (tenantId < 0 || ownerId <= 0 || workflowId <= 0 || runId == Guid.Empty)
        {
            return null;
        }

        var failureClass = Classify(error);
        return LoopFeedbackRecord.Create(
            tenantId,
            ownerId,
            workflowId.ToString(),
            ChangeSetTargetType.Workflow,
            "runtime-failure",
            $"Workflow runtime failure observed (workflow {workflowId}; class {failureClass}).",
            LoopFeedbackSource.Runtime,
            LoopFeedbackSeverity.Error,
            LoopFeedbackDisposition.CreateProposal,
            correlationId: runId.ToString("N"));
    }

    private static string Classify(string? error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            return "execution";
        }

        if (error.Contains("timeout", StringComparison.OrdinalIgnoreCase)
            || error.Contains("超时", StringComparison.OrdinalIgnoreCase))
        {
            return "timeout";
        }

        if (error.Contains("validation", StringComparison.OrdinalIgnoreCase)
            || error.Contains("引用", StringComparison.OrdinalIgnoreCase)
            || error.Contains("校验", StringComparison.OrdinalIgnoreCase))
        {
            return "validation";
        }

        if (error.Contains("cancel", StringComparison.OrdinalIgnoreCase)
            || error.Contains("中止", StringComparison.OrdinalIgnoreCase))
        {
            return "cancelled";
        }

        return "execution";
    }
}
