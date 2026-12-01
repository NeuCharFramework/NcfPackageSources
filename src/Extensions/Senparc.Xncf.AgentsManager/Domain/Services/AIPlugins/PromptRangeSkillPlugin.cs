/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: PromptRangeSkillPlugin.cs
    File description: Related implementation.

    Created by: Senparc - 20261016

    Modified by: Senparc - 20261021
    Change description: v0.19.0 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.19.1 update AdminChat with PromptRange Skill integration

    Modified by: Senparc - 20261119
    Change description: v0.19.4 Localized agent management and task surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.0.0 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Add admin chat-tool task orchestration and MCP-aware chat improvements.

----------------------------------------------------------------*/

using System.ComponentModel;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.SemanticKernel;
using Senparc.Xncf.PromptRange.Abstractions.Skills;

namespace Senparc.Xncf.AgentsManager.Domain.Services.AIPlugins;

/// <summary>
/// Exposes published PromptRange Skills to AgentsManager without coupling agents to PromptRange entities.
/// </summary>
public sealed class PromptRangeSkillPlugin
{
    private readonly ISkillCatalog _catalog;
    private readonly ISkillExecutor _executor;
    private readonly IReadOnlyDictionary<string, AgentSkillBinding> _bindings;

    /// <summary>
    /// Initializes the published Skill catalog/executor bridge and optional Agent bindings.
    /// </summary>
    /// <param name="catalog">The published Skill catalog.</param>
    /// <param name="executor">The Skill execution service.</param>
    /// <param name="bindings">Optional enabled Skill bindings for the Agent.</param>
    public PromptRangeSkillPlugin(
        ISkillCatalog catalog,
        ISkillExecutor executor,
        IReadOnlyDictionary<string, AgentSkillBinding> bindings = null)
    {
        _catalog = catalog;
        _executor = executor;
        _bindings = bindings;
    }

    /// <summary>
    /// Lists published PromptRange Skills allowed for this Agent binding.
    /// </summary>
    /// <returns>A JSON array of available Skill metadata and versions.</returns>
    [KernelFunction]
    [Description("List published PromptRange Skills that this agent may use.")]
    public async Task<string> ListSkillsAsync()
    {
        var skills = await _catalog.ListAsync(new SkillQuery(
            PublishedOnly: true,
            CallerModule: "AgentsManager",
            AllowedSkillIds: _bindings?.Keys.ToArray()));
        return JsonSerializer.Serialize(skills.Select(skill => new
        {
            skill.SkillId,
            skill.Name,
            skill.Description,
            skill.CurrentVersion,
            Versions = skill.Versions.Select(version => version.PromptCode)
        }));
    }

    /// <summary>
    /// Executes a published Skill only when it is explicitly enabled in the Agent binding.
    /// </summary>
    /// <param name="skillId">The stable Skill identifier or SkillCode.</param>
    /// <param name="input">The user input passed to the Skill.</param>
    /// <param name="version">An optional concrete PromptCode version.</param>
    /// <returns>The Skill output, or a binding-denied message.</returns>
    [KernelFunction]
    [Description("Execute one published PromptRange Skill by SkillId and optional PromptCode version.")]
    public async Task<string> ExecuteSkillAsync(
        [Description("Stable SkillId or SkillCode")] string skillId,
        [Description("User input passed to the Skill")] string input,
        [Description("Optional concrete PromptCode such as Range-T1-A1")] string version = null)
    {
        if (_bindings == null ||
            !_bindings.TryGetValue(skillId, out var binding) ||
            !binding.Enabled)
        {
            return "该 Agent 未显式绑定此 Skill，无法执行。";
        }

        var result = await _executor.ExecuteAsync(new SkillExecutionRequest(
            skillId,
            version ?? binding.Version,
            input,
            new SkillExecutionContext(
                "AgentsManager",
                Mode: SkillExecutionMode.Production,
                Arguments: null,
                Policy: binding.Policy)));
        return result.Output;
    }
}
