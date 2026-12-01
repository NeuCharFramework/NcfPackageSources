/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AgentTemplateDto.cs
    File description: AgentTemplateDto related implementation

    Created by: Senparc - 20240616

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20260804
    Change description: v0.14.0-preview9 Updated module behavior and related support.

    Modified by: Senparc - 20260813
    Change description: v0.15.0-preview11 Updated module behavior and related support.

    Modified by: Senparc - 20260817
    Change description: v0.16.0 Updated module behavior and related support.

    Modified by: Senparc - 20260817
    Change description: v0.16.0 Updated module behavior and related support.

    Modified by: Senparc - 20260822
    Change description: v0.16.0 Updated module behavior and related support.

    Modified by: Senparc - 20261021
    Change description: v0.19.0 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.19.1 Updated module behavior and related support.

    Modified by: Senparc - 20261111
    Change description: v0.19.3 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.19.4 Localized agent management and task surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.0.0 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Add admin chat-tool task orchestration and MCP-aware chat improvements.

----------------------------------------------------------------*/

using Microsoft.Identity.Client;
using Senparc.Ncf.Core.Models;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models;
using Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.PromptRange.Models.DatabaseModel.Dto;
using Senparc.Xncf.Connectors.Abstractions;
using Senparc.Xncf.PromptRange.Abstractions.Skills;
using Senparc.Xncf.Workspace.Abstractions;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models.Dto
{
    /// <summary>
    /// Transfers Agent-template configuration and runtime summary data across application-service boundaries.
    /// </summary>
    public class AgentTemplateDto : DtoBase<int>
    {
        /// <summary>
        /// name
        /// </summary>
        public string Name { get;  set; }

        /// <summary>
        /// Gets or sets the system prompt used as the Agent's initial instruction.
        /// </summary>
        public string SystemMessage { get;  set; }

        /// <summary>
        /// whether enabled
        /// </summary>
        public bool Enable { get;  set; }

        /// <summary>
        /// description
        /// </summary>
        public string Description { get;  set; }

        /// <summary>
        /// Gets or sets the prompt-range code associated with the template.
        /// </summary>
        public string PromptCode { get;  set; }

        /// <summary>
        /// Gets or sets the hook platform used for notifications.
        /// </summary>
        public HookRobotType HookRobotType { get;  set; }

        /// <summary>
        /// Gets or sets the hook platform parameter.
        /// </summary>
        public string HookRobotParameter { get; set; }

        public string Avastar { get; set; }

        /// <summary>
        /// Gets or sets the serialized plugin/function binding names.
        /// </summary>
        public string FunctionCallNames { get; set; }

        /// <summary>
        /// Gets or sets the structured plugin, function, and Workflow bindings.
        /// </summary>
        public List<AgentFunctionBindingDto> FunctionBindings { get; set; } = new();

        /// <summary>
        /// Gets or sets the serialized MCP endpoint bindings.
        /// </summary>
        public string McpEndpoints { get; set; }

        public int? KnowledgeBaseId { get; set; }

        /// <summary>
        /// Gets or sets how the Agent obtains its AI model.
        /// </summary>
        public AgentModelBindingMode ModelBinding { get; set; } = AgentModelBindingMode.InheritPromptRange;

        /// <summary>
        /// Gets or sets the selected AI model identifier when manual binding is used.
        /// </summary>
        public int? AiModelId { get; set; }

        public string SkillBindingsJson { get; set; }

        public string WorkspacePolicyJson { get; set; }

        public string ConnectorBindingsJson { get; set; }

        public List<AgentSkillBinding> SkillBindings
        {
            get
            {
                if (string.IsNullOrWhiteSpace(SkillBindingsJson))
                {
                    return new List<AgentSkillBinding>();
                }

                try
                {
                    return System.Text.Json.JsonSerializer.Deserialize<List<AgentSkillBinding>>(SkillBindingsJson) ?? new();
                }
                catch (System.Text.Json.JsonException)
                {
                    return new List<AgentSkillBinding>();
                }
            }
            set => SkillBindingsJson = System.Text.Json.JsonSerializer.Serialize(value ?? new());
        }

        public WorkspacePolicy WorkspacePolicy
        {
            get => string.IsNullOrWhiteSpace(WorkspacePolicyJson)
                ? new WorkspacePolicy()
                : System.Text.Json.JsonSerializer.Deserialize<WorkspacePolicy>(WorkspacePolicyJson) ?? new WorkspacePolicy();
            set => WorkspacePolicyJson = System.Text.Json.JsonSerializer.Serialize(value ?? new WorkspacePolicy());
        }

        public List<AgentConnectorBinding> ConnectorBindings
        {
            get
            {
                if (string.IsNullOrWhiteSpace(ConnectorBindingsJson))
                {
                    return new List<AgentConnectorBinding>();
                }

                try
                {
                    return System.Text.Json.JsonSerializer.Deserialize<List<AgentConnectorBinding>>(ConnectorBindingsJson) ?? new();
                }
                catch (System.Text.Json.JsonException)
                {
                    return new List<AgentConnectorBinding>();
                }
            }
            set => ConnectorBindingsJson = System.Text.Json.JsonSerializer.Serialize(value ?? new());
        }

        /// Gets or sets whether this template represents the reserved human Agent.
        public bool IsHuman { get; set; }

        /// Gets or sets whether this template is a system-owned Agent.
        public bool IsSystemAgent { get; set; }

        public string SystemAgentKind { get; set; }

        /// <summary>Gets the pending ChangeSet identifier when an edit is awaiting approval.</summary>
        public string PendingChangeSetId { get; set; }

        /// <summary>Gets the pending ChangeSet lifecycle status.</summary>
        public string PendingChangeStatus { get; set; }

        /// <summary>Indicates whether a human approval is required before the edit is effective.</summary>
        public bool HumanApprovalRequired { get; set; }

        public string KnowledgeBaseName { get; set; }

        public int CompletedConversationRounds { get; set; }

        public int CompletedTaskCount { get; set; }

        public long PromptTokens { get; set; }

        public long CompletionTokens { get; set; }

        public long TotalTokens { get; set; }

        public double AverageResponseMilliseconds { get; set; }

        public DateTime? LastActiveTime { get; set; }

        /// <summary>
        /// Initializes an empty Agent template DTO for binding.
        /// </summary>
        public AgentTemplateDto() { }

        /// <summary>
        /// Initializes an Agent template DTO with prompt, hook, function, knowledge-base,
        /// and model-binding configuration.
        /// </summary>
        /// <param name="name">The Agent display name.</param>
        /// <param name="systemMessage">The system message or PromptRange reference.</param>
        /// <param name="enable">Whether the Agent is enabled.</param>
        /// <param name="description">The Agent description.</param>
        /// <param name="promptCode">The optional PromptRange code.</param>
        /// <param name="hookRobotType">The hook type.</param>
        /// <param name="hookRobotParameter">The hook parameter.</param>
        /// <param name="avastar">The optional avatar.</param>
        /// <param name="functionCallNames">The function binding data.</param>
        /// <param name="mcpEndpoints">The MCP endpoint data.</param>
        /// <param name="knowledgeBaseId">The optional knowledge-base identifier.</param>
        /// <param name="modelBinding">The model-binding mode.</param>
        /// <param name="aiModelId">The optional manually selected model identifier.</param>
        public AgentTemplateDto(string name, string systemMessage, bool enable, string description, string promptCode = null, HookRobotType hookRobotType = default, string hookRobotParameter = null, string avastar = null, string functionCallNames = null, string mcpEndpoints = null, int? knowledgeBaseId = null, AgentModelBindingMode modelBinding = AgentModelBindingMode.InheritPromptRange, int? aiModelId = null)
        {
            Name = name;
            SystemMessage = systemMessage;
            Enable = enable;
            Description = description;
            PromptCode = promptCode;
            HookRobotType = hookRobotType;
            HookRobotParameter = hookRobotParameter;
            Avastar = avastar;
            FunctionCallNames = functionCallNames;
            McpEndpoints = mcpEndpoints;
            KnowledgeBaseId = knowledgeBaseId;
            ModelBinding = modelBinding;
            AiModelId = aiModelId;
        }
    }

    public class AgentTemplateDto_UpdateOrCreate:AgentTemplateDto {

    }

    public class AgentFunctionBindingDto
    {
        /// <summary>plugin、function or workflow。</summary>
        public string Kind { get; set; }

        /// Gets or sets the stable binding key.
        public string Key { get; set; }

        /// Gets or sets the display name of the binding.
        public string Name { get; set; }

        public string Description { get; set; }
        public string ModuleUid { get; set; }
        public string FunctionKey { get; set; }
        public int? WorkflowId { get; set; }
    }

    public class AgentTemplateSimpleStatusDto : AgentTemplateDto
    {
        public int ChattingCount { get; set; }
        public float Score { get; set; }
        public bool HasPublishedA2A { get; set; }
        public bool PublishedA2AEnabled { get; set; }
    }

    public class AgentTemplateStatusDto
    {
        public AgentTemplateDto AgentTemplateDto { get; set; }

        public PromptItemDto PromptItemDto { get; set; }
        public PromptRangeDto PromptRangeDto { get; set; }

        public AIModelDto AIModelDto { get; set; }
    }
}
