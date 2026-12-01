/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AgentWorkflowReferenceValidator.cs
    File description: AgentWorkflowReferenceValidator.cs related implementation

    Created by: Senparc - 20260822

    Modified by: Senparc - 20260822
    Change description: v0.16.0 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.19.4 Localized agent management and task surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.0.0 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Add admin chat-tool task orchestration and MCP-aware chat improvements.

----------------------------------------------------------------*/

using Senparc.Xncf.AgentsManager.Abstractions;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models.Dto;
using Senparc.Xncf.NeuCharWorkflow.Abstractions.Workflow;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.AgentsManager.Domain.Services;

/// <summary>
/// Resolves Agent, Group and Workflow references as one directed graph.
/// The graph is read at validation time, so a multi-level cycle cannot hide behind
/// an intermediate Agent, Group or sub-workflow.
/// </summary>
public sealed class AgentWorkflowReferenceValidator : IAgentWorkflowReferenceValidator
{
    private readonly AgentsTemplateService _agentService;
    private readonly ChatGroupService _groupService;
    private readonly ChatGroupMemberService _memberService;
    private readonly IWorkflowDependencyProvider? _workflowProvider;

    /// <summary>
    /// Initializes the cross-resource reference validator.
    /// </summary>
    /// <param name="agentService">The Agent template service.</param>
    /// <param name="groupService">The ChatGroup service.</param>
    /// <param name="memberService">The ChatGroup membership service.</param>
    /// <param name="workflowProvider">The optional Workflow dependency provider.</param>
    public AgentWorkflowReferenceValidator(
        AgentsTemplateService agentService,
        ChatGroupService groupService,
        ChatGroupMemberService memberService,
        IWorkflowDependencyProvider? workflowProvider = null)
    {
        _agentService = agentService;
        _groupService = groupService;
        _memberService = memberService;
        _workflowProvider = workflowProvider;
    }

    /// <summary>
    /// Validates whether Agent or Group references reachable from a workflow can call
    /// the same workflow, preventing indirect cycles.
    /// </summary>
    /// <param name="workflowId">The workflow being saved.</param>
    /// <param name="adminUserId">The administrator owner identifier.</param>
    /// <param name="references">The Agent/Group references declared by the workflow.</param>
    /// <param name="cancellationToken">The graph traversal cancellation token.</param>
    /// <returns>A localized validation error, or <see langword="null"/> when no cycle is found.</returns>
    public async Task<string?> ValidateWorkflowReferencesAsync(
        int workflowId,
        int adminUserId,
        IReadOnlyCollection<AgentWorkflowReference> references,
        CancellationToken cancellationToken = default)
    {
        if (workflowId <= 0 || references == null || references.Count == 0)
        {
            return null;
        }

        if (_workflowProvider == null)
        {
            return "NeuChar Workflow 模块未安装或未开启，无法验证 Workflow 循环引用。";
        }

        foreach (var reference in references.Where(item => item != null && item.Id > 0))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var reachesWorkflow = reference.Kind?.ToLowerInvariant() switch
            {
                "agent" => await AgentReachesWorkflowAsync(
                    reference.Id,
                    workflowId,
                    adminUserId,
                    new HashSet<string>(StringComparer.OrdinalIgnoreCase),
                    cancellationToken).ConfigureAwait(false),
                "group" => await GroupReachesWorkflowAsync(
                    reference.Id,
                    workflowId,
                    adminUserId,
                    new HashSet<string>(StringComparer.OrdinalIgnoreCase),
                    cancellationToken).ConfigureAwait(false),
                _ => false
            };

            if (reachesWorkflow)
            {
                return "工作流引用的 Agent/Group 通过 Function Calling 间接调用当前工作流，保存会形成循环引用。";
            }
        }

        return null;
    }

    /// <summary>
    /// Validates whether workflow bindings attached to an Agent can reach that same Agent
    /// through nested Workflow, Agent, or Group references.
    /// </summary>
    /// <param name="agentId">The Agent being saved.</param>
    /// <param name="adminUserId">The administrator owner identifier.</param>
    /// <param name="workflowIds">The workflow identifiers bound to the Agent.</param>
    /// <param name="cancellationToken">The graph traversal cancellation token.</param>
    /// <returns>A localized validation error, or <see langword="null"/> when no cycle is found.</returns>
    public async Task<string?> ValidateAgentBindingsAsync(
        int agentId,
        int adminUserId,
        IReadOnlyCollection<int> workflowIds,
        CancellationToken cancellationToken = default)
    {
        if (agentId <= 0)
        {
            return null;
        }

        var workflowBindings = (workflowIds ?? Array.Empty<int>())
            .Where(id => id > 0)
            .Distinct()
            .ToList();
        if (workflowBindings.Count == 0)
        {
            return null;
        }

        if (_workflowProvider == null)
        {
            return "NeuChar Workflow 模块未安装或未开启，无法保存 Workflow 绑定。";
        }

        if (adminUserId <= 0)
        {
            return "当前管理员身份不可用，无法验证 Workflow 循环引用。";
        }

        foreach (var workflowId in workflowBindings)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var reachesAgent = await WorkflowReachesAgentAsync(
                workflowId,
                agentId,
                adminUserId,
                new HashSet<string>(StringComparer.OrdinalIgnoreCase),
                cancellationToken).ConfigureAwait(false);
            if (reachesAgent)
            {
                return "该 Workflow 的多级 Agent/Group/子工作流引用会回到当前 Agent，已拒绝保存以避免循环调用。";
            }
        }

        return null;
    }

    /// <summary>
    /// Traverses workflow bindings reachable from an Agent until the target workflow is found.
    /// </summary>
    /// <param name="agentId">The Agent to traverse.</param>
    /// <param name="targetWorkflowId">The workflow being searched for.</param>
    /// <param name="adminUserId">The owner identifier used by Workflow lookups.</param>
    /// <param name="path">The current traversal path used for cycle suppression.</param>
    /// <param name="cancellationToken">The traversal cancellation token.</param>
    /// <returns><see langword="true"/> when the target workflow is reachable.</returns>
    private async Task<bool> AgentReachesWorkflowAsync(
        int agentId,
        int targetWorkflowId,
        int adminUserId,
        HashSet<string> path,
        CancellationToken cancellationToken)
    {
        var nodeKey = $"agent:{agentId}";
        if (!path.Add(nodeKey))
        {
            return false;
        }

        var agent = await _agentService.GetObjectAsync(item => item.Id == agentId).ConfigureAwait(false);
        if (agent == null)
        {
            return false;
        }

        foreach (var binding in AgentFunctionBindingCodec.Parse(agent.FunctionCallNames)
            .Where(AgentFunctionBindingCodec.IsWorkflowBinding))
        {
            var workflowId = ParseWorkflowId(binding);
            if (workflowId <= 0)
            {
                continue;
            }

            if (workflowId == targetWorkflowId)
            {
                return true;
            }

            if (await WorkflowReachesWorkflowOrAgentAsync(
                    workflowId,
                    targetWorkflowId,
                    null,
                    adminUserId,
                    new HashSet<string>(path, StringComparer.OrdinalIgnoreCase),
                    cancellationToken).ConfigureAwait(false))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Traverses a workflow graph until a target Agent is reached.
    /// </summary>
    /// <param name="workflowId">The workflow to traverse.</param>
    /// <param name="targetAgentId">The Agent being searched for.</param>
    /// <param name="adminUserId">The owner identifier used by Workflow lookups.</param>
    /// <param name="path">The current traversal path.</param>
    /// <param name="cancellationToken">The traversal cancellation token.</param>
    /// <returns><see langword="true"/> when the target Agent is reachable.</returns>
    private async Task<bool> WorkflowReachesAgentAsync(
        int workflowId,
        int targetAgentId,
        int adminUserId,
        HashSet<string> path,
        CancellationToken cancellationToken)
    {
        return await WorkflowReachesWorkflowOrAgentAsync(
            workflowId,
            null,
            targetAgentId,
            adminUserId,
            path,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Traverses Workflow dependency edges toward an optional target workflow or Agent.
    /// </summary>
    /// <param name="workflowId">The workflow to traverse.</param>
    /// <param name="targetWorkflowId">The optional workflow target.</param>
    /// <param name="targetAgentId">The optional Agent target.</param>
    /// <param name="adminUserId">The owner identifier used by Workflow lookups.</param>
    /// <param name="path">The current traversal path.</param>
    /// <param name="cancellationToken">The traversal cancellation token.</param>
    /// <returns><see langword="true"/> when either target is reachable.</returns>
    private async Task<bool> WorkflowReachesWorkflowOrAgentAsync(
        int workflowId,
        int? targetWorkflowId,
        int? targetAgentId,
        int adminUserId,
        HashSet<string> path,
        CancellationToken cancellationToken)
    {
        var nodeKey = $"workflow:{workflowId}";
        if (!path.Add(nodeKey))
        {
            return false;
        }

        var snapshot = await _workflowProvider.GetSnapshotAsync(
            workflowId,
            adminUserId,
            cancellationToken).ConfigureAwait(false);
        if (snapshot == null)
        {
            return false;
        }

        foreach (var reference in snapshot.References ?? Array.Empty<WorkflowDependencyReference>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.Equals(reference.Kind, "workflow", StringComparison.OrdinalIgnoreCase))
            {
                if (targetWorkflowId == reference.Id)
                {
                    return true;
                }

                if (await WorkflowReachesWorkflowOrAgentAsync(
                        reference.Id,
                        targetWorkflowId,
                        targetAgentId,
                        adminUserId,
                        new HashSet<string>(path, StringComparer.OrdinalIgnoreCase),
                        cancellationToken).ConfigureAwait(false))
                {
                    return true;
                }
            }
            else if (string.Equals(reference.Kind, "agent", StringComparison.OrdinalIgnoreCase))
            {
                if (targetAgentId == reference.Id)
                {
                    return true;
                }

                if (await AgentReachesWorkflowOrAgentAsync(
                        reference.Id,
                        targetWorkflowId,
                        targetAgentId,
                        adminUserId,
                        new HashSet<string>(path, StringComparer.OrdinalIgnoreCase),
                        cancellationToken).ConfigureAwait(false))
                {
                    return true;
                }
            }
            else if (string.Equals(reference.Kind, "group", StringComparison.OrdinalIgnoreCase)
                     && await GroupReachesWorkflowOrAgentAsync(
                         reference.Id,
                         targetWorkflowId,
                         targetAgentId,
                         adminUserId,
                         new HashSet<string>(path, StringComparer.OrdinalIgnoreCase),
                         cancellationToken).ConfigureAwait(false))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Traverses workflow bindings reachable from an Agent toward an optional workflow or Agent target.
    /// </summary>
    /// <param name="agentId">The Agent to traverse.</param>
    /// <param name="targetWorkflowId">The optional workflow target.</param>
    /// <param name="targetAgentId">The optional Agent target.</param>
    /// <param name="adminUserId">The owner identifier used by Workflow lookups.</param>
    /// <param name="path">The current traversal path.</param>
    /// <param name="cancellationToken">The traversal cancellation token.</param>
    /// <returns><see langword="true"/> when either target is reachable.</returns>
    private async Task<bool> AgentReachesWorkflowOrAgentAsync(
        int agentId,
        int? targetWorkflowId,
        int? targetAgentId,
        int adminUserId,
        HashSet<string> path,
        CancellationToken cancellationToken)
    {
        var nodeKey = $"agent:{agentId}";
        if (!path.Add(nodeKey))
        {
            return false;
        }

        if (targetAgentId == agentId)
        {
            return true;
        }

        var agent = await _agentService.GetObjectAsync(item => item.Id == agentId).ConfigureAwait(false);
        if (agent == null)
        {
            return false;
        }

        foreach (var binding in AgentFunctionBindingCodec.Parse(agent.FunctionCallNames)
            .Where(AgentFunctionBindingCodec.IsWorkflowBinding))
        {
            var workflowId = ParseWorkflowId(binding);
            if (workflowId <= 0)
            {
                continue;
            }

            if (targetWorkflowId == workflowId)
            {
                return true;
            }

            if (await WorkflowReachesWorkflowOrAgentAsync(
                    workflowId,
                    targetWorkflowId,
                    targetAgentId,
                    adminUserId,
                    new HashSet<string>(path, StringComparer.OrdinalIgnoreCase),
                    cancellationToken).ConfigureAwait(false))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Traverses all agents belonging to a Group toward a target workflow.
    /// </summary>
    /// <param name="groupId">The Group to traverse.</param>
    /// <param name="targetWorkflowId">The workflow being searched for.</param>
    /// <param name="adminUserId">The owner identifier used by Workflow lookups.</param>
    /// <param name="path">The current traversal path.</param>
    /// <param name="cancellationToken">The traversal cancellation token.</param>
    /// <returns><see langword="true"/> when the target workflow is reachable.</returns>
    private async Task<bool> GroupReachesWorkflowAsync(
        int groupId,
        int targetWorkflowId,
        int adminUserId,
        HashSet<string> path,
        CancellationToken cancellationToken)
        => await GroupReachesWorkflowOrAgentAsync(
            groupId,
            targetWorkflowId,
            null,
            adminUserId,
            path,
            cancellationToken).ConfigureAwait(false);

    /// <summary>
    /// Traverses group members and designated Group agents toward an optional workflow or Agent target.
    /// </summary>
    /// <param name="groupId">The Group to traverse.</param>
    /// <param name="targetWorkflowId">The optional workflow target.</param>
    /// <param name="targetAgentId">The optional Agent target.</param>
    /// <param name="adminUserId">The owner identifier used by Workflow lookups.</param>
    /// <param name="path">The current traversal path.</param>
    /// <param name="cancellationToken">The traversal cancellation token.</param>
    /// <returns><see langword="true"/> when either target is reachable.</returns>
    private async Task<bool> GroupReachesWorkflowOrAgentAsync(
        int groupId,
        int? targetWorkflowId,
        int? targetAgentId,
        int adminUserId,
        HashSet<string> path,
        CancellationToken cancellationToken)
    {
        var nodeKey = $"group:{groupId}";
        if (!path.Add(nodeKey))
        {
            return false;
        }

        var group = await _groupService.GetObjectAsync(item => item.Id == groupId).ConfigureAwait(false);
        if (group == null)
        {
            return false;
        }

        var agentIds = (await _memberService.GetFullListAsync(item => item.ChatGroupId == groupId)
                .ConfigureAwait(false))
            .Select(item => item.AgentTemplateId)
            .Concat(new[] { group.AdminAgentTemplateId, group.EnterAgentTemplateId })
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        foreach (var agentId in agentIds)
        {
            if (targetAgentId == agentId)
            {
                return true;
            }

            if (await AgentReachesWorkflowOrAgentAsync(
                    agentId,
                    targetWorkflowId,
                    targetAgentId,
                    adminUserId,
                    new HashSet<string>(path, StringComparer.OrdinalIgnoreCase),
                    cancellationToken).ConfigureAwait(false))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Resolves a workflow binding identifier from its explicit ID or legacy key field.
    /// </summary>
    /// <param name="binding">The binding to inspect.</param>
    /// <returns>The workflow identifier or zero when no valid identifier exists.</returns>
    private static int ParseWorkflowId(AgentFunctionBindingDto binding)
    {
        if (binding?.WorkflowId > 0)
        {
            return binding.WorkflowId.Value;
        }

        return int.TryParse(binding?.Key, out var id) ? id : 0;
    }
}
