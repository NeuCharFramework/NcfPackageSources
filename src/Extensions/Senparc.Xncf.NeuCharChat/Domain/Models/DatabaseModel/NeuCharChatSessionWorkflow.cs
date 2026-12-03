/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatSessionWorkflow.cs
    File description: NeuCharChatSessionWorkflow.cs related implementation

    Created by: Senparc - 20260821

    Modified by: Senparc - 20260822
    Change description: v0.6.0 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;

/// <summary>
/// Represents the Neu Char Chat Session Workflow.
/// </summary>
[Table(Register.DATABASE_PREFIX + nameof(NeuCharChatSessionWorkflow))]
[Serializable]
public class NeuCharChatSessionWorkflow : EntityBase<int>
{
    [Required]
    public int SessionId { get; private set; }

    [Required]
    public int WorkflowId { get; private set; }

    [Required, MaxLength(200)]
    public string WorkflowName { get; private set; }

    [MaxLength(400)]
    public string WorkflowDescription { get; private set; }

    [Required]
    public DateTime AddedTime { get; private set; }

    [ForeignKey(nameof(SessionId))]
    public virtual NeuCharChatSession Session { get; private set; }

    private NeuCharChatSessionWorkflow() { }

    public NeuCharChatSessionWorkflow(
        int sessionId,
        int workflowId,
        string workflowName,
        string workflowDescription)
    {
        if (sessionId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sessionId));
        }
        if (workflowId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(workflowId));
        }

        SessionId = sessionId;
        WorkflowId = workflowId;
        WorkflowName = string.IsNullOrWhiteSpace(workflowName) ? $"Workflow #{workflowId}" : workflowName.Trim();
        WorkflowDescription = workflowDescription?.Trim();
        AddedTime = DateTime.Now;
    }
}
