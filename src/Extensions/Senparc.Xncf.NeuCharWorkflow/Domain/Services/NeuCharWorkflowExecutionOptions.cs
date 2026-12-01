/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharWorkflowExecutionOptions.cs
    File description: Workflow execution admission settings

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

namespace Senparc.Xncf.NeuCharWorkflow.Domain.Services;

/// <summary>
/// Configures in-process admission limits for background Workflow runs.
/// </summary>
/// <remarks>
/// These limits are a defense-in-depth guard for one host process. A shared
/// gateway or distributed admission store is still required for multi-instance
/// deployments.
/// </remarks>
public sealed class NeuCharWorkflowExecutionOptions
{
    /// <summary>Maximum active runs for one Workflow owner and Workflow.</summary>
    public int MaxConcurrentRunsPerWorkflow { get; set; } = 4;

    /// <summary>Maximum active runs across all Workflows owned by one administrator.</summary>
    public int MaxConcurrentRunsPerOwner { get; set; } = 16;

    /// <summary>Maximum non-scheduled starts for one Workflow per rolling minute.</summary>
    public int MaxStartsPerWorkflowPerMinute { get; set; } = 30;

    /// <summary>Maximum non-scheduled starts across one owner's Workflows per rolling minute.</summary>
    public int MaxStartsPerOwnerPerMinute { get; set; } = 60;

    /// <summary>
    /// Returns a normalized copy so invalid configuration cannot disable the guard.
    /// </summary>
    public NeuCharWorkflowExecutionOptions Normalize() => new()
    {
        MaxConcurrentRunsPerWorkflow = NormalizePositive(MaxConcurrentRunsPerWorkflow, 4),
        MaxConcurrentRunsPerOwner = NormalizePositive(MaxConcurrentRunsPerOwner, 16),
        MaxStartsPerWorkflowPerMinute = NormalizePositive(MaxStartsPerWorkflowPerMinute, 30),
        MaxStartsPerOwnerPerMinute = NormalizePositive(MaxStartsPerOwnerPerMinute, 60)
    };

    private static int NormalizePositive(int value, int fallback) =>
        value > 0 ? value : fallback;
}
