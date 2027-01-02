/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: ChatGroupService.cs
    File description: Related implementation.

    Created by: Senparc - 20240616

    Modified by: Senparc - 20260701
    Change description: v0.11.0-preview2 Updated module behavior and related support.

    Modified by: Senparc - 20260701
    Change description: v0.11.0-preview2 synchronize changes within the master/main baseline and complete recursive dependency version handling

    Modified by: Senparc - 20260702
    Change description: v0.11.0-preview2 synchronize changes within the master/main baseline and complete recursive dependency version handling

    Modified by: Senparc - 20260704
    Change description: v0.11.0-preview2 Updated module behavior and related support.

    Modified by: Senparc - 20260705
    Change description: v0.11.1-preview3 Updated module behavior and related support.

    Modified by: Senparc - 20260705
    Change description: v0.11.2-preview4 Updated module behavior and related support.

    Modified by: Senparc - 20260804
    Change description: v0.14.0-preview9 Updated module behavior and related support.

    Modified by: Senparc - 20260813
    Change description: v0.15.0-preview11 Updated module behavior and related support.

    Modified by: Senparc - 20260815
    Change description: v0.15.0-preview20 Updated module behavior and related support.

    Modified by: Senparc - 20260817
    Change description: v0.16.0 Updated module behavior and related support.

    Modified by: Senparc - 20260817
    Change description: v0.16.0 Updated module behavior and related support.

    Modified by: Senparc - 20260822
    Change description: v0.16.0 Updated module behavior and related support.

    Modified by: Senparc - 20260829
    Change description: v0.17.0 Updated module behavior and related support.

    Modified by: Senparc - 20261006
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261009
    Change description: v0.18.3 Updated module behavior and related support.

    Modified by: Senparc - 20261021
    Change description: v0.19.0 Updated module behavior and related support.

    Modified by: Senparc - 20261028
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.19.1 Enhance ChatGroupService with task management and concurrency handling

    Modified by: Senparc - 20261111
    Change description: v0.19.3 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.19.4 Localized agent management and task surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.0.0 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.2 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.2 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261215
    Change description: v1.0.2-preview.4 Refine ChatGroup task documentation and service behavior.

    Modified by: Senparc - 20261231
    Change description: v1.1.1-preview.5 Preserve remote workflow failures and cancellation.

    Modified by: Senparc - 20270102
    Change description: v1.1.1-preview.6 Align the module-reported version with the package version.

----------------------------------------------------------------*/

#nullable enable annotations

using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using Senparc.AI;
using Senparc.AI.AgentKernel;
using Senparc.AI.AgentKernel.Extensions;
using Senparc.AI.AgentKernel.Handlers;
using Senparc.AI.Entities;
using Senparc.AI.Interfaces;
using Senparc.CO2NET;
using Senparc.CO2NET.Cache;
using Senparc.CO2NET.Extensions;
using Senparc.CO2NET.Trace;
using Senparc.Ncf.Core;
using Senparc.Ncf.Core.Config;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Ncf.Shared.Abstractions.NeuBell;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Xncf.AgentsManager.ACL;
using Senparc.Xncf.AgentsManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.AgentsManager.Domain.Models.Usage;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models.Dto;
using Senparc.Xncf.AIKernel.Domain.Models;
using Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.PromptRange.Domain.Models.DatabaseModel;
using Senparc.Xncf.PromptRange.Domain.Services;
using Senparc.Xncf.KnowledgeBase.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Threading;
using ChatMessage = Microsoft.Extensions.AI.ChatMessage;

namespace Senparc.Xncf.AgentsManager.Domain.Services;

/// <summary>
/// Captures the terminal state and identity of a chat-group execution task.
/// </summary>
public sealed record ChatGroupRunResult(
    int ChatTaskId,
    int ChatGroupId,
    string ChatGroupName,
    ChatTask_Status Status);

public class ChatGroupService : ServiceBase<ChatGroup>
{
    // Keep this aligned with Microsoft.Agents.AI.Workflows.AIAgentExtensions.GetDescriptiveId().
    // GroupChat events use this executor ID instead of the raw AIAgent.Id.
    private static readonly Regex WorkflowExecutorIdInvalidNameChars =
        new("[^0-9A-Za-z]+", RegexOptions.CultureInvariant);

    private sealed class AgentRuntimeContext
    {
        public required string ParticipantKey { get; init; }
        public required string ParticipantKind { get; init; }
        public int? LocalAgentTemplateId { get; init; }
        public int? RemoteAgentId { get; init; }
        public int? RemoteTimeoutSeconds { get; init; }
        public AgentTemplate? Template { get; init; }
        public AgentTemplateDto? TemplateDto { get; init; }
        public required AIAgent Agent { get; init; }
        public IWantToRun? Runner { get; init; }
        public ChatClientAgentOptions? AgentOptions { get; init; }
        public SenparcAiSetting? Setting { get; init; }
        public bool RequireHumanApproval { get; init; }
        public bool IsHumanParticipant { get; init; }

        public bool IsRemote => RemoteAgentId.HasValue;
    }

    private sealed class AgentRunResult
    {
        public bool HasOutput { get; init; }
        public string OutputText { get; init; } = string.Empty;
        public bool ShouldExit { get; init; }
    }

    private sealed class HumanApprovalExecutionResult
    {
        public string Output { get; init; } = string.Empty;
        public UsageDetails Usage { get; init; }
    }

    private sealed class FallbackConversationTurn
    {
        public required string Speaker { get; init; }
        public required string Message { get; init; }
    }

    /// <summary>
    /// Maximum number of rounds used when a request does not provide an explicit limit.
    /// </summary>
    public const int DefaultChatMaxRound = 20;

    /// <summary>
    /// Minimum effective round count accepted by chat-group execution.
    /// </summary>
    public const int MinEffectiveChatRounds = 2;

    /// <summary>
    /// Maximum effective round count accepted by chat-group execution.
    /// </summary>
    public const int MaxEffectiveChatRounds = 50;

    private const int DefaultMaxOutputTokens = 2000;
    private const float DefaultTemperature = 0.3f;
    private const float DefaultTopP = 0.3f;

    /// <summary>
    /// Tracks background chat-group execution tasks so completion and failure can be observed.
    /// </summary>
    public static List<Task> TaskList = new List<Task>();

    private readonly IBaseObjectCacheStrategy _cache;
    private readonly ChatTaskStreamHub _chatTaskStreamHub;
    private readonly HumanInTheLoopRequestStore _humanInTheLoopRequestStore;
    private readonly AgentsManagerNeuBellProvider _agentsManagerNeuBellProvider;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ChatTaskCancellationRegistry _cancellationRegistry;

    /// <summary>
    /// Initializes the chat-group service and its task, approval, notification, and scope dependencies.
    /// </summary>
    /// <param name="repo">Repository for chat-group persistence.</param>
    /// <param name="serviceProvider">Dependency-injection provider used by the base service.</param>
    /// <param name="cache">Cache strategy used for shared agent and group data.</param>
    /// <param name="chatTaskStreamHub">Hub used to publish task stream events.</param>
    /// <param name="humanInTheLoopRequestStore">Store used to coordinate approval requests.</param>
    /// <param name="agentsManagerNeuBellProvider">Notification provider for agent-management changes.</param>
    /// <param name="scopeFactory">Factory used to isolate background task scopes.</param>
    /// <param name="cancellationRegistry">Registry used to cancel active chat tasks.</param>
    public ChatGroupService(
        IRepositoryBase<ChatGroup> repo,
        IServiceProvider serviceProvider,
        IBaseObjectCacheStrategy cache,
        ChatTaskStreamHub chatTaskStreamHub,
        HumanInTheLoopRequestStore humanInTheLoopRequestStore,
        AgentsManagerNeuBellProvider agentsManagerNeuBellProvider,
        IServiceScopeFactory scopeFactory,
        ChatTaskCancellationRegistry cancellationRegistry)
        : base(repo, serviceProvider)
    {
        _cache = cache;
        _chatTaskStreamHub = chatTaskStreamHub;
        _humanInTheLoopRequestStore = humanInTheLoopRequestStore;
        _agentsManagerNeuBellProvider = agentsManagerNeuBellProvider;
        _scopeFactory = scopeFactory;
        _cancellationRegistry = cancellationRegistry;
    }

    /// <summary>
    /// Starts chat-group execution in the background and returns after the task has been registered.
    /// Completion, failure, and cancellation are tracked through <see cref="TaskList"/>.
    /// </summary>
    /// <param name="request">The chat-group, prompt, round-limit, and execution options.</param>
    /// <returns>A completed task indicating that background execution was scheduled.</returns>
    /// <exception cref="NcfExceptionBase">Thrown when the request fails validation.</exception>
    public Task RunChatGroupInThread(ChatGroupRunCommand request)
    {
        FillOwnerFromCurrentAdminContext(request);
        ValidateRunRequest(request);
        var task = RunChatGroupExecutionCoreAsync(request);
        TrackBackgroundTask(task);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Starts chat-group execution in the background and waits until the execution result is available.
    /// </summary>
    /// <param name="request">The chat-group, prompt, round-limit, and execution options.</param>
    /// <returns>A task that completes with the terminal chat-group run result.</returns>
    /// <exception cref="NcfExceptionBase">Thrown when the request fails validation.</exception>
    public async Task<ChatGroupRunResult> StartChatGroupInThreadAsync(ChatGroupRunCommand request)
    {
        FillOwnerFromCurrentAdminContext(request);
        ValidateRunRequest(request);
        var started = new TaskCompletionSource<ChatGroupRunResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var task = RunChatGroupExecutionCoreAsync(request, started);
        TrackBackgroundTask(task, started);
        return await started.Task;
    }

    /// <summary>
    /// Registers a background task and forwards completion, cancellation, and failure
    /// to the optional result source.
    /// </summary>
    /// <param name="task">The background execution task.</param>
    /// <param name="started">Optional completion source receiving the terminal result.</param>
    private static void TrackBackgroundTask(
        Task<ChatGroupRunResult> task, TaskCompletionSource<ChatGroupRunResult> started = null)
    {
        lock (TaskList)
        {
            TaskList.Add(task);
        }

        _ = task.ContinueWith(completedTask =>
        {
            lock (TaskList)
            {
                TaskList.Remove(completedTask);
            }

            if (completedTask.IsFaulted && completedTask.Exception != null)
            {
                var error = completedTask.Exception.GetBaseException();
                started?.TrySetException(error);
                SenparcTrace.BaseExceptionLog(error);
            }
            else if (completedTask.IsCanceled)
            {
                started?.TrySetCanceled();
            }
            else
            {
                started?.TrySetResult(completedTask.Result);
            }
        }, TaskScheduler.Default);
    }

    /// <summary>
    /// Validates the required chat-group execution request fields.
    /// </summary>
    /// <param name="request">The request to validate.</param>
    /// <exception cref="NcfExceptionBase">Thrown when the group, task name, or prompt is missing.</exception>
    private static void ValidateRunRequest(ChatGroupRunCommand request)
    {
        if (request == null)
        {
            throw new NcfExceptionBase(AgentsManagerResource.Get(
                "Agents.Error.MissingRunRequest", "未提供聊天组启动请求。"));
        }

        if (request.ChatGroupId <= 0)
        {
            throw new NcfExceptionBase(AgentsManagerResource.Get(
                "Agents.Error.InvalidChatGroup", "未选择有效的聊天组。"));
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new NcfExceptionBase(AgentsManagerResource.Get(
                "Agents.Error.MissingTaskName", "未填写任务标题。"));
        }

        if (string.IsNullOrWhiteSpace(request.PromptCommand))
        {
            throw new NcfExceptionBase(AgentsManagerResource.Get(
                "Agents.Error.MissingPromptCommand", "未填写任务描述。"));
        }
    }

    /// <summary>
    /// Runs a chat group using the awaitable execution path without exposing its result.
    /// </summary>
    /// <param name="request">The chat-group, prompt, round-limit, and execution options.</param>
    /// <returns>A task that completes after the execution finishes.</returns>
    public Task RunChatGroupAwaitAsync(ChatGroupRunCommand request)
    {
        FillOwnerFromCurrentAdminContext(request);
        return RunChatGroupExecutionCoreAsync(request);
    }

    /// <summary>
    /// Runs a chat group using the awaitable execution path and returns its terminal result.
    /// </summary>
    /// <param name="request">The chat-group, prompt, round-limit, and execution options.</param>
    /// <returns>A task that completes with the terminal chat-group run result.</returns>
    public Task<ChatGroupRunResult> RunChatGroupAwaitWithResultAsync(ChatGroupRunCommand request)
    {
        FillOwnerFromCurrentAdminContext(request);
        return RunChatGroupExecutionCoreAsync(request);
    }

    /// <summary>
    /// Fills a missing run owner from the authenticated administrator context before
    /// the request enters background execution.
    /// </summary>
    /// <param name="request">The run request whose owner should be completed.</param>
    private void FillOwnerFromCurrentAdminContext(ChatGroupRunCommand request)
    {
        if (request == null || request.AdminUserId > 0)
        {
            return;
        }

        try
        {
            var adminUserId = _serviceProvider
                .GetService<IAdminWorkContextProvider>()
                ?.GetAdminWorkContext()
                ?.AdminUserId ?? 0;
            if (adminUserId > 0)
            {
                request.AdminUserId = adminUserId;
            }
        }
        catch
        {
            // Background callers must provide an explicit owner when no HTTP context exists.
        }
    }

    /// <summary>
    /// Executes a chat-group task inside an isolated dependency-injection and tenant scope,
    /// coordinating members, rounds, approvals, history, cancellation, and persistence.
    /// </summary>
    /// <param name="request">The chat-group execution request.</param>
    /// <param name="started">Optional completion source for background callers.</param>
    /// <returns>A task containing the terminal chat-group result.</returns>
    /// <exception cref="NcfExceptionBase">Thrown when the group, model, participants, or execution configuration is invalid.</exception>
    private async Task<ChatGroupRunResult> RunChatGroupExecutionCoreAsync(
        ChatGroupRunCommand request, TaskCompletionSource<ChatGroupRunResult> started = null)
    {
        CancellationToken cancellationToken = request.CancellationToken;
        cancellationToken.ThrowIfCancellationRequested();



        var tenantSnapshot = RequestTenantSnapshot.Capture(_serviceProvider);

        IDisposable activeOptimizationScope = null;
        if (!string.IsNullOrWhiteSpace(request.CorrelationId))
        {
            activeOptimizationScope = PromptOptimizationAgentBridge.BeginActiveRequestScope(request.CorrelationId);
            PromptOptimizationAgentBridge.SetFallbackCorrelationId(request.CorrelationId);
        }

        var scope = SenparcDI.GetServiceProvider(true).CreateScope();
        var services = scope.ServiceProvider;
        tenantSnapshot.Restore(services);

        ChatTask chatTask = null;
        ChatTaskService chatTaskService = null;
        string runningKey = null;
        var hasRemoteParticipants = false;
        var preparedBuilds = new List<AgentTemplateRunnerBuildResult>();

        try
        {
            var groupId = request.ChatGroupId;
            var aiModelId = request.AiModelId;
            var personality = request.Personality;
            var userCommand = request.PromptCommand;
            var logger = new StringBuilder();
            var effectiveHumanPolicy = HumanInTheLoopPolicyResolver.Resolve(
                request.HumanInTheLoopLevel,
                request.PluginToolPermission,
                request.McpToolPermission,
                request.RequireHumanApproval,
                request.IncludeHumanParticipant);
            var effectiveWorkflowTurns = Math.Clamp(
                request.ChatMaxRound > 0 ? request.ChatMaxRound : DefaultChatMaxRound,
                MinEffectiveChatRounds,
                MaxEffectiveChatRounds);

            var chatGroupMemberService = services.GetRequiredService<ChatGroupMemberService>();
            var chatGroupRemoteMemberService = services.GetRequiredService<ChatGroupRemoteMemberService>();
            var agentTemplateService = services.GetRequiredService<AgentsTemplateService>();
            var remoteA2AAgentFactory = services.GetRequiredService<RemoteA2AAgentFactory>();
            var promptItemService = services.GetRequiredService<PromptItemService>();
            var aiModelService = services.GetRequiredService<AIModelService>();
            chatTaskService = services.GetRequiredService<ChatTaskService>();
            var chatGroupHistoryService = services.GetRequiredService<ChatGroupHistoryService>();
            var chatGroupService = services.GetRequiredService<ChatGroupService>();

            var chatGroup = await chatGroupService.GetObjectAsync(x => x.Id == groupId);
            if (chatGroup == null)
            {
                throw new NcfExceptionBase(AgentsManagerResource.Format(
                    "Agents.Error.ChatGroupNotFound", "聊天组不存在：{0}", groupId));
            }

            if (!chatGroup.Enable)
            {
                throw new NcfExceptionBase(AgentsManagerResource.Format(
                    "Agents.Error.ChatGroupDisabled", "聊天组“{0}”已停用，不能创建新的执行任务。", chatGroup.Name));
            }

            var groupMembers = await chatGroupMemberService.GetFullListAsync(
                z => z.ChatGroupId == groupId,
                includes: "AgentTemplate");
            if (groupMembers.Any(member => member.AgentTemplate?.IsHuman == true)
                && !effectiveHumanPolicy.IncludeHumanParticipant)
            {
                effectiveHumanPolicy = effectiveHumanPolicy with { IncludeHumanParticipant = true };
                logger.AppendLine("Group 已配置 Human 参与者，本次任务将自动包含 Human。");
            }


            if (aiModelId <= 0)
            {
                var adminAgent = await agentTemplateService.GetObjectAsync(z => z.Id == chatGroup.AdminAgentTemplateId);
                if (adminAgent != null && AgentTemplateRunner.IsPromptRangeReference(adminAgent.PromptCode))
                {
                    try
                    {
                        var adminPrompt = await promptItemService.GetBestPromptAsync(adminAgent.PromptCode.Trim(), true);
                        if (adminPrompt != null && adminPrompt.ModelId > 0)
                        {
                            aiModelId = adminPrompt.ModelId;
                        }
                    }
                    catch
                    {

                    }
                }
            }

            if (aiModelId <= 0 && !HasConfiguredChatModel(Senparc.AI.Config.SenparcAiSetting))
            {
                var fallbackChatModel = await aiModelService.GetObjectAsync(z =>
                    z.ConfigModelType == ConfigModelType.Chat
                    && z.ModelId != null
                    && z.ModelId != string.Empty);
                if (fallbackChatModel == null)
                {
                    throw new NcfExceptionBase(
                        "当前系统默认 AI 配置没有 Chat 模型名称，AIKernel 中也没有可用的 Chat 模型。" +
                        "请在 AIKernel 模型配置中填写 ModelId，或在启动任务时选择有效模型。");
                }

                aiModelId = fallbackChatModel.Id;
                logger.AppendLine(
                    $"系统默认 AI 配置缺少 Chat 模型名称，已改用 AIKernel 模型：{fallbackChatModel.Alias}（ID：{fallbackChatModel.Id}）。");
            }

            var chatGroupDto = chatGroupService.Mapping<ChatGroupDto>(chatGroup);
            var chatTaskDto = new ChatTaskDto(
                request.Name,
                groupId,
                aiModelId,
                ChatTask_Status.Waiting,
                userCommand,
                request.Description,
                personality,
                request.HookPlatform,
                request.HookParameter,
                false,
                DateTime.Now,
                DateTime.Now,
                null)
            {
                ExecutionPolicyCaptured = true,
                AdminUserId = request.AdminUserId > 0
                    ? request.AdminUserId
                    : int.TryParse(request.HumanRecipientUserId, out var ownerAdminUserId)
                        ? ownerAdminUserId
                        : 0,
                RequireHumanApproval = request.RequireHumanApproval,
                HumanInTheLoopLevel = effectiveHumanPolicy.Level,
                PluginToolPermission = effectiveHumanPolicy.PluginTools,
                McpToolPermission = effectiveHumanPolicy.McpTools,
                IncludeHumanParticipant = effectiveHumanPolicy.IncludeHumanParticipant,
                ChatMaxRound = effectiveWorkflowTurns
            };

            chatTask = await chatTaskService.CreateTask(chatTaskDto);
            chatTaskDto = chatTaskService.Mapping<ChatTaskDto>(chatTask);
            await chatTaskService.SetStatus(ChatTask_Status.Chatting, chatTask);
            chatTaskDto = chatTaskService.Mapping<ChatTaskDto>(chatTask);




            cancellationToken = _cancellationRegistry.Register(chatTask.Id, cancellationToken);

            runningKey = chatTaskService.GetChatTaskRunCacheKey(chatTask.Id);
            await _cache.SetAsync(runningKey, new RunningChatTaskDto { ChatTaskDto = chatTaskDto });
            PublishStatusEvent(chatTask.Id, ChatTask_Status.Chatting);
            started?.TrySetResult(CreateRunResult(chatTask, chatGroup));

            logger.Append($"开始运行 {chatGroup.Name}");

            #region Legacy section

            var senparcAiSetting = Senparc.AI.Config.SenparcAiSetting;

            if (aiModelId != 0)
            {
                var aiModel = await aiModelService.GetObjectAsync(z => z.Id == aiModelId);
                if (aiModel == null)
                {
                    throw new NcfExceptionBase(AgentsManagerResource.Format(
                    "Agents.Error.AiModelNotFound", "当前选择的 AI 模型不存在：{0}", aiModelId));
                }

                var aiModelDto = aiModelService.Mapper.Map<AIModelDto>(aiModel);
                senparcAiSetting = aiModelService.BuildSenparcAiSetting(aiModelDto);
            }
            else if (senparcAiSetting is SenparcAiSetting defaultSetting)
            {

                var defaultModel = AgentModelFallbackResolver.BuildModelDtoFromSetting(defaultSetting, "AgentsManager.RequestDefault");
                if (defaultModel != null)
                {
                    senparcAiSetting = aiModelService.BuildSenparcAiSetting(defaultModel);
                }
            }

            #endregion

            #region Legacy section

            var memberCollection = new List<(int AgentTemplateId, string Uid)>();

            foreach (var member in groupMembers)
            {
                if (member.AgentTemplate.Enable is false)
                {
                    logger.AppendLine($"智能体【{member.AgentTemplate.Name}】目前为关闭状态，跳过对话");
                    continue;
                }

                memberCollection.Add((member.AgentTemplateId, member.UID));
            }

            if (groupMembers.All(z => z.AgentTemplateId != chatGroup.AdminAgentTemplateId))
            {
                memberCollection.Add((chatGroup.AdminAgentTemplateId, "Admin"));
            }

            if (groupMembers.All(z => z.AgentTemplateId != chatGroup.EnterAgentTemplateId))
            {
                memberCollection.Add((chatGroup.EnterAgentTemplateId, "Enter"));
            }

            if (effectiveHumanPolicy.IncludeHumanParticipant)
            {
                var humanTemplate = await EnsureHumanParticipantAsync(agentTemplateService);
                if (memberCollection.All(z => z.AgentTemplateId != humanTemplate.Id))
                {
                    memberCollection.Add((humanTemplate.Id, "Human"));
                    logger.AppendLine("本次运行已按 HIL 策略加入 Human 参与者。");
                }
            }

            memberCollection = memberCollection
                .GroupBy(m => m.AgentTemplateId)
                .Select(g => g.First())
                .ToList();

            #endregion

            var agentTemplateRunner = services.GetRequiredService<AgentTemplateRunner>();
            var runtimeContexts = new List<AgentRuntimeContext>();
            var humanRoundIndex = 1;

            foreach (var member in memberCollection)
            {
                var template = await agentTemplateService.GetObjectAsync(x => x.Id == member.AgentTemplateId);
                if (template == null || !template.Enable)
                {
                    continue;
                }

                var templateDto = agentTemplateService.Mapper.Map<AgentTemplateDto>(template);
                if (template.IsHuman)
                {
                    if (!effectiveHumanPolicy.IncludeHumanParticipant)
                    {
                        continue;
                    }

                    var currentHumanRoundIndex = humanRoundIndex;
                    var humanAgent = new HumanParticipantAgent(
                        _humanInTheLoopRequestStore,
                        chatTask.Id,
                        $"human:{template.Id}",
                        pending => HandleHumanRequestCreatedAsync(
                            pending,
                            chatTask,
                            chatTaskService,
                            request.HumanRecipientUserId,
                            currentHumanRoundIndex,
                            tenantSnapshot),
                        (pending, decision) => HandleHumanRequestResolvedAsync(
                            pending,
                            decision,
                            chatTask,
                            chatTaskService,
                            tenantSnapshot),
                        request.CorrelationId,
                        request.HumanRecipientUserId);

                    runtimeContexts.Add(new AgentRuntimeContext
                    {
                        ParticipantKey = $"human:{template.Id}",
                        ParticipantKind = HumanParticipantConstants.ParticipantKind,
                        LocalAgentTemplateId = template.Id,
                        Template = template,
                        TemplateDto = null,
                        Agent = humanAgent,
                        RequireHumanApproval = false,
                        IsHumanParticipant = true
                    });
                    humanRoundIndex++;
                    continue;
                }

                var build = await agentTemplateRunner.BuildAsync(
                    template,
                    userCommand,
                    new AgentTemplateRunRequest
                    {
                        ProfileName = AgentTemplateRunRequest.LocalChatGroupCompatibleProfile,
                        RunnerName = $"{template.Name}-{member.Uid}",
                        AllowFunctionCalls = true,
                        RequireHumanApproval = request.RequireHumanApproval,
                        HumanInTheLoopLevel = effectiveHumanPolicy.Level,
                        PluginToolPermission = effectiveHumanPolicy.PluginTools,
                        McpToolPermission = effectiveHumanPolicy.McpTools,
                        DefaultSetting = senparcAiSetting,
                        UseTemplateModelSettings = personality,
                        UseTemplatePromptParameters = personality,
                        MaxOutputTokens = DefaultMaxOutputTokens,
                        Temperature = DefaultTemperature,
                        TopP = DefaultTopP,
                        DiagnosticId = $"chat-task-{chatTask.Id}",
                        AdminUserId = int.TryParse(request.HumanRecipientUserId, out var adminUserId)
                            ? adminUserId
                            : 0,
                        LimitConnectors = request.LimitConnectors,
                        ConnectorInstanceIds = request.ConnectorInstanceIds
                    },
                    onExecutionInfo: message => logger.AppendLine(message));
                if (!build.Success)
                {
                    throw new NcfExceptionBase(build.ErrorMessage);
                }

                preparedBuilds.Add(build);
                SenparcTrace.SendCustomLog(
                    "AgentsManager.ChatGroup.AgentPrepared",
                    $"Group={chatGroup.Id}; Task={chatTask.Id}; " +
                    AgentModelRequestDiagnostics.DescribeBuild(template, build));

                runtimeContexts.Add(new AgentRuntimeContext
                {
                    ParticipantKey = $"local:{template.Id}",
                    ParticipantKind = "Local",
                    LocalAgentTemplateId = template.Id,
                    Template = template,
                    TemplateDto = templateDto,
                    Agent = build.Runner.Kernel.ChatClientAgent,
                    Runner = build.Runner,
                    AgentOptions = CloneAgentOptions(build.AgentOptions),
                    Setting = build.EffectiveSetting as SenparcAiSetting,
                    RequireHumanApproval = effectiveHumanPolicy.PluginTools == ToolPermissionMode.RequireApproval
                        || effectiveHumanPolicy.McpTools == ToolPermissionMode.RequireApproval
                });
            }

            var remoteGroupMembers = await chatGroupRemoteMemberService.GetFullListAsync(
                z => z.ChatGroupId == groupId,
                includes: nameof(ChatGroupRemoteMember.RemoteAgent));
            foreach (var remoteMember in remoteGroupMembers)
            {
                if (!remoteMember.Enable || remoteMember.RemoteAgent == null || !remoteMember.RemoteAgent.Enable)
                {
                    var remoteName = remoteMember.RemoteAgent?.Name ?? remoteMember.RemoteAgentId.ToString();
                    logger.AppendLine($"远程智能体【{remoteName}】目前为关闭状态，跳过对话");
                    continue;
                }

                hasRemoteParticipants = true;
                try
                {
                    var remoteAgent = await remoteA2AAgentFactory.CreateAsync(remoteMember.RemoteAgent, cancellationToken);
                    runtimeContexts.Add(new AgentRuntimeContext
                    {
                        ParticipantKey = RemoteA2AAgentFactory.BuildParticipantKey(remoteMember.RemoteAgentId),
                        ParticipantKind = "RemoteA2A",
                        RemoteAgentId = remoteMember.RemoteAgentId,
                        RemoteTimeoutSeconds = remoteMember.RemoteAgent.TimeoutSeconds,
                        Agent = remoteAgent
                    });
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    throw new NcfExceptionBase($"远程智能体【{remoteMember.RemoteAgent.Name}】无法加入 ChatGroup：{ex.Message}", ex);
                }
            }

            if (runtimeContexts.Count == 0)
            {
                throw new NcfExceptionBase(AgentsManagerResource.Format(
                    "Agents.Error.NoEnabledAgents", "聊天组【{0}】没有可用的启用智能体。", chatGroup.Name));
            }

            var adminContext = runtimeContexts.FirstOrDefault(z => z.LocalAgentTemplateId == chatGroup.AdminAgentTemplateId)
                ?? throw new NcfExceptionBase(AgentsManagerResource.Format(
                    "Agents.Error.AdminAgentNotFound", "聊天组【{0}】未找到有效群主智能体（ID：{1}）。", chatGroup.Name, chatGroup.AdminAgentTemplateId));

            var enterContext = runtimeContexts.FirstOrDefault(z => z.LocalAgentTemplateId == chatGroup.EnterAgentTemplateId)
                ?? adminContext;

            if (runtimeContexts.Count == 1)
            {
                var singleAgentResult = await RunSingleAgentAsync(
                    enterContext,
                    userCommand,
                    aiModelService,
                    logger,
                    chatGroup,
                    chatGroupDto,
                    chatTaskDto,
                    chatGroupHistoryService,
                    runningKey,
                    chatTask,
                    chatTaskService,
                    1,
                    cancellationToken,
                    request.CorrelationId,
                    request.HumanRecipientUserId);

                if (!singleAgentResult.HasOutput)
                {
                    logger.AppendLine($"[{chatGroup.Name}] 单智能体执行未返回可显示文本。");
                }

                if (chatTask.Status == ChatTask_Status.Cancelled)
                {
                    await _cache.RemoveFromCacheAsync(runningKey);
                    return CreateRunResult(chatTask, chatGroup);
                }

                await chatTaskService.SetStatus(ChatTask_Status.Finished, chatTask);
                await _cache.RemoveFromCacheAsync(runningKey);
                PublishStatusEvent(chatTask.Id, ChatTask_Status.Finished);
                SenparcTrace.SendCustomLog($"Agents 运行结果（组：{chatGroup.Name}）", logger.ToString());
                return CreateRunResult(chatTask, chatGroup);
            }

            var multiAgentContexts = runtimeContexts
                .OrderByDescending(z => z.ParticipantKey == adminContext.ParticipantKey)
                .ThenByDescending(z => z.ParticipantKey == enterContext.ParticipantKey)
                .ToList();
            var hasHumanParticipants = multiAgentContexts.Any(z => z.IsHumanParticipant);
            var effectiveContextSharingMode = ResolveContextSharingMode(
                chatGroup.ContextSharingMode,
                remoteGroupMembers
                    .Where(z => z.Enable && z.RemoteAgent?.Enable == true)
                    .Select(z => z.ContextSharingMode),
                hasRemoteParticipants);

            if (multiAgentContexts.Count < 2)
            {
                throw new NcfExceptionBase(AgentsManagerResource.Format(
                    "Agents.Error.MultiAgentMinMembers", "聊天组【{0}】多智能体协作至少需要两个启用智能体。", chatGroup.Name));
            }

            #region Legacy section

#pragma warning disable MAAIW001
            Workflow workflow = AgentWorkflowBuilder
                .CreateGroupChatBuilderWith(agents =>
                {
                    var manager = new ContextSharingRoundRobinGroupChatManager(
                        agents,
                        effectiveContextSharingMode,
                        async (_, history, _) =>
                        {
                            var latestText = history?
                                .Reverse()
                                .Select(ChatGroupTextHelpers.ExtractChatMessageText)
                                .FirstOrDefault(z => !string.IsNullOrWhiteSpace(z));

                            return ChatGroupTextHelpers.IsExitSignal(latestText);
                        });

                    manager.MaximumIterationCount = effectiveWorkflowTurns;
                    return manager;
                })
                .AddParticipants(multiAgentContexts.Select(z => z.Agent).ToList())
                .WithName(chatGroup.Name)
                .WithDescription(string.IsNullOrWhiteSpace(chatGroup.Description) ? "AgentsManager ChatGroup Workflow" : chatGroup.Description)
                .Build();

            var taskPrompt = BuildWorkflowPrompt(
                adminContext.Agent.Name,
                multiAgentContexts.Select(z => z.Agent.Name),
                userCommand,
                effectiveContextSharingMode);

            var contextByExecutorId = BuildRuntimeContextIndex(runtimeContexts);

            var state = new ChatGroupRunState();

            bool CanAcceptNextAgentResponse()
            {
                if (CanPersistNextChatRound(state.RoundIndex, effectiveWorkflowTurns))
                {
                    return true;
                }

                if (!state.RoundLimitReached)
                {
                    logger.AppendLine(
                        $"[{chatGroup.Name}] 已达到最大对话轮数（{effectiveWorkflowTurns}），不再记录后续 Agent 输出。");
                    state.RoundLimitReached = true;
                }

                state.ShouldExit = true;
                return false;
            }

            async Task PersistAgentResponseAsync(
                string responseKey,
                string executorId,
                string messageText,
                UsageDetails usageDetails,
                DateTime? responseStartedAt)
            {
                var normalizedText = (messageText ?? string.Empty).Trim();
                if (normalizedText.Length == 0 || string.IsNullOrWhiteSpace(executorId))
                {
                    return;
                }

                if (!CanAcceptNextAgentResponse())
                {
                    return;
                }

                responseKey ??= Guid.NewGuid().ToString("n");

                if (!string.IsNullOrWhiteSpace(responseKey)
                    && state.FinalizedResponseKeys.Contains(responseKey))
                {
                    return;
                }

                state.RoundIndex += 1;
                var responseMilliseconds = responseStartedAt.HasValue
                    ? Math.Max(0, (int)Math.Round((DateTime.Now - responseStartedAt.Value).TotalMilliseconds))
                    : 0;

                var usageSnapshot = BuildUsageSnapshot(
                    usageDetails,
                    responseMilliseconds,
                    state.RoundIndex,
                    responseKey);

                if (TryResolveRuntimeContext(contextByExecutorId, executorId, out var speakerContext))
                {
                    if (!string.IsNullOrWhiteSpace(responseKey)
                        && !state.StreamedResponseKeys.Contains(responseKey))
                    {
                        await PublishSyntheticChunkEventsAsync(
                            chatTask.Id,
                            speakerContext.LocalAgentTemplateId,
                            speakerContext.Agent.Name,
                            responseKey,
                            normalizedText,
                            state.RoundIndex,
                            speakerContext.ParticipantKey,
                            speakerContext.ParticipantKind);
                        state.StreamedResponseKeys.Add(responseKey);
                    }

                    var history = await SaveAgentMessageAsync(
                        speakerContext,
                        normalizedText,
                        chatGroup,
                        chatGroupDto,
                        chatTaskDto,
                        chatGroupHistoryService,
                        chatTask,
                        chatTaskService,
                        logger,
                        usageSnapshot);

                    PublishMessageEvent(
                        chatTask.Id,
                        history?.Id,
                        speakerContext.LocalAgentTemplateId,
                        speakerContext.Agent.Name,
                        responseKey,
                        normalizedText,
                        usageSnapshot,
                        speakerContext.ParticipantKey,
                        speakerContext.ParticipantKind);
                }
                else
                {
                    logger.AppendLine($"[{chatGroup.Name}]组 {executorId} 发送消息：{normalizedText}");
                }

                if (!string.IsNullOrWhiteSpace(responseKey))
                {
                    state.FinalizedResponseKeys.Add(responseKey);
                }

                if (ChatGroupTextHelpers.IsExitSignal(normalizedText))
                {
                    state.ShouldExit = true;
                }
            }

            // Persist the buffered response for the active executor before the
            // group advances to another participant or completes the turn.
            async Task FlushActiveResponseAsync()
            {
                if (state.ActiveResponseText.Length == 0 || string.IsNullOrWhiteSpace(state.ActiveExecutorId))
                {
                    state.ActiveResponseText.Clear();
                    state.ActiveResponseKey = null;
                    state.ActiveExecutorId = null;
                    state.ActiveUsageDetails = null;
                    state.ActiveResponseStartedAt = null;
                    return;
                }

                await PersistAgentResponseAsync(
                    state.ActiveResponseKey,
                    state.ActiveExecutorId,
                    state.ActiveResponseText.ToString(),
                    state.ActiveUsageDetails,
                    state.ActiveResponseStartedAt);

                state.ActiveResponseText.Clear();
                state.ActiveResponseKey = null;
                state.ActiveExecutorId = null;
                state.ActiveUsageDetails = null;
                state.ActiveResponseStartedAt = null;
            }

            bool TryCaptureToolInvocationFailure(
                IEnumerable<AIContent> contents,
                string executorId)
            {
                var failure = contents?
                    .OfType<FunctionResultContent>()
                    .FirstOrDefault(z => z.Exception != null);
                if (failure?.Exception == null)
                {
                    return false;
                }

                var root = failure.Exception.GetBaseException();
                var toolName = state.PendingToolNamesByCallId.TryGetValue(failure.CallId ?? string.Empty, out var knownToolName)
                    ? knownToolName
                    : "Function";
                state.ToolInvocationFailed = true;
                state.WorkflowFailed = true;
                state.ToolFailureExecutorId = executorId ?? string.Empty;
                state.WorkflowFailureReason =
                    $"工具“{toolName}”执行失败：{root.GetType().Name}: {root.Message}";
                logger.AppendLine($"[{chatGroup.Name}] {state.WorkflowFailureReason}");
                SenparcTrace.SendCustomLog(
                    "AgentsManager.ToolInvocation.WorkflowFailed",
                    $"Group={chatGroup.Id}; Task={chatTask.Id}; Executor={executorId}; " +
                    $"CallId={failure.CallId}; Tool={toolName}; Error={root.GetType().Name}: {root.Message}");
                return true;
            }

            StreamingRun run = null;
            try
            {


                run = await InProcessExecution.OffThread.RunStreamingAsync(
                    workflow,
                    new List<ChatMessage> { new(ChatRole.User, taskPrompt) },
                    cancellationToken: cancellationToken);

                var emittedTurnTokens = 0;
                var idleSuperStepCount = 0;
                var startNextSuperStepWithTurnToken = true;

                while (!state.ShouldExit)
                {
                    var keepRunning = await _cache.GetAsync<RunningChatTaskDto>(runningKey);
                    if (keepRunning == null)
                    {
                        logger.Append($"任务已被强制停止：{chatTask.Name}");
                        await FlushActiveResponseAsync();
                        await chatTaskService.SetStatus(ChatTask_Status.Cancelled, chatTask);
                        PublishStatusEvent(chatTask.Id, ChatTask_Status.Cancelled);
                        return CreateRunResult(chatTask, chatGroup);
                    }

                    if (startNextSuperStepWithTurnToken)
                    {
                        var turnTokenAccepted = await run.TrySendMessageAsync(new TurnToken(emitEvents: true));
                        if (turnTokenAccepted)
                        {
                            emittedTurnTokens += 1;
                        }
                        else
                        {
                            var rejectedStatus = await run.GetStatusAsync();
                            if (rejectedStatus == RunStatus.Ended)
                            {
                                break;
                            }

                            logger.AppendLine($"[{chatGroup.Name}] TurnToken 未被接收，当前状态：{rejectedStatus}");
                        }
                    }
                    else
                    {


                        startNextSuperStepWithTurnToken = true;
                    }

                    var hadEventsInCurrentSuperStep = false;
                    var workflowRequestReceived = false;



                    await foreach (var workflowEvent in run.WatchStreamAsync(blockOnPendingRequest: false, cancellationToken))
                    {
                        hadEventsInCurrentSuperStep = true;

                        if (workflowEvent is SuperStepCompletedEvent)
                        {
                            var stepStatus = await run.GetStatusAsync(cancellationToken);
                            if (stepStatus is RunStatus.Idle or RunStatus.PendingRequests or RunStatus.Ended)
                            {
                                break;
                            }
                        }

                        var loopKeepRunning = await _cache.GetAsync<RunningChatTaskDto>(runningKey);
                        if (loopKeepRunning == null)
                        {
                            logger.Append($"任务已被强制停止：{chatTask.Name}");
                            await FlushActiveResponseAsync();
                            await chatTaskService.SetStatus(ChatTask_Status.Cancelled, chatTask);
                            PublishStatusEvent(chatTask.Id, ChatTask_Status.Cancelled);
                            return CreateRunResult(chatTask, chatGroup);
                        }

                        switch (workflowEvent)
                        {
                            case AgentResponseUpdateEvent updateEvent:
                                {
                                    if (TryCaptureToolInvocationFailure(
                                            updateEvent.Update.Contents,
                                            updateEvent.ExecutorId))
                                    {
                                        state.ShouldExit = true;
                                        break;
                                    }

                                    if (!CanAcceptNextAgentResponse())
                                    {
                                        break;
                                    }

                                    var responseId = updateEvent.Update.ResponseId
                                                     ?? updateEvent.Update.MessageId;

                                    if (string.IsNullOrWhiteSpace(responseId))
                                    {
                                        responseId = string.Equals(state.ActiveExecutorId, updateEvent.ExecutorId, StringComparison.OrdinalIgnoreCase)
                                            && !string.IsNullOrWhiteSpace(state.ActiveResponseKey)
                                            ? state.ActiveResponseKey
                                            : Guid.NewGuid().ToString("n");
                                    }

                                    if (!string.Equals(state.ActiveResponseKey, responseId, StringComparison.Ordinal))
                                    {
                                        await FlushActiveResponseAsync();
                                        state.ActiveResponseKey = responseId;
                                        state.ActiveExecutorId = updateEvent.ExecutorId;
                                        state.ActiveUsageDetails = null;
                                        state.ActiveResponseStartedAt = DateTime.Now;
                                    }

                                    var updateText = ChatGroupTextHelpers.ExtractAgentResponseUpdateText(updateEvent.Update);
                                    if (!string.IsNullOrEmpty(updateText))
                                    {
                                        state.ActiveResponseText.Append(updateText);

                                        if (TryResolveRuntimeContext(contextByExecutorId, updateEvent.ExecutorId, out var streamContext))
                                        {
                                            state.StreamedResponseKeys.Add(responseId);
                                            PublishChunkEvent(
                                                chatTask.Id,
                                                streamContext.LocalAgentTemplateId,
                                                streamContext.Agent.Name,
                                                responseId,
                                                updateText,
                                                state.RoundIndex + 1,
                                                streamContext.ParticipantKey,
                                                streamContext.ParticipantKind);
                                        }
                                    }

                                    var usageContent = updateEvent.Update.Contents?
                                        .FirstOrDefault(z => z is UsageContent) as UsageContent;
                                    if (usageContent?.Details != null)
                                    {
                                        state.ActiveUsageDetails = usageContent.Details;
                                    }

                                    break;
                                }
                            case AgentResponseEvent responseEvent:
                                {
                                    var executorId = responseEvent.ExecutorId;
                                    var response = responseEvent.Response;
                                    if (response == null || string.IsNullOrWhiteSpace(executorId))
                                    {
                                        break;
                                    }
                                    if (TryCaptureToolInvocationFailure(
                                            response.Messages.SelectMany(z => z.Contents),
                                            executorId))
                                    {
                                        state.ShouldExit = true;
                                        break;
                                    }

                                    if (!CanAcceptNextAgentResponse())
                                    {
                                        break;
                                    }

                                    var responseId = response.ResponseId;
                                    if (string.IsNullOrWhiteSpace(responseId))
                                    {
                                        responseId = string.Equals(state.ActiveExecutorId, executorId, StringComparison.OrdinalIgnoreCase)
                                            && !string.IsNullOrWhiteSpace(state.ActiveResponseKey)
                                            ? state.ActiveResponseKey
                                            : Guid.NewGuid().ToString("n");
                                    }

                                    var responseText = ChatGroupTextHelpers.ExtractAgentResponseText(response);

                                    if (string.Equals(state.ActiveResponseKey, responseId, StringComparison.Ordinal))
                                    {
                                        if (state.ActiveUsageDetails == null && response.Usage != null)
                                        {
                                            state.ActiveUsageDetails = response.Usage;
                                        }

                                        if (state.ActiveResponseText.Length == 0 && !string.IsNullOrWhiteSpace(responseText))
                                        {
                                            state.ActiveResponseText.Append(responseText);
                                        }

                                        await FlushActiveResponseAsync();
                                        break;
                                    }

                                    await FlushActiveResponseAsync();
                                    await PersistAgentResponseAsync(
                                        responseId,
                                        executorId,
                                        responseText,
                                        response.Usage,
                                        DateTime.Now);

                                    break;
                                }
                            case WorkflowOutputEvent outputEvent:
                                {
                                    var executorId = outputEvent.ExecutorId;
                                    if (string.IsNullOrWhiteSpace(executorId))
                                    {
                                        break;
                                    }

                                    switch (outputEvent.Data)
                                    {
                                        case AgentResponse outputResponse:
                                            {
                                                if (TryCaptureToolInvocationFailure(
                                                    outputResponse.Messages.SelectMany(z => z.Contents),
                                                    executorId))
                                                {
                                                    state.ShouldExit = true;
                                                    break;
                                                }

                                                if (!CanAcceptNextAgentResponse())
                                                {
                                                    break;
                                                }

                                                var outputResponseId = outputResponse.ResponseId;
                                                if (string.IsNullOrWhiteSpace(outputResponseId))
                                                {
                                                    outputResponseId = Guid.NewGuid().ToString("n");
                                                }

                                                await FlushActiveResponseAsync();
                                                await PersistAgentResponseAsync(
                                                    outputResponseId,
                                                    executorId,
                                                    ChatGroupTextHelpers.ExtractAgentResponseText(outputResponse),
                                                    outputResponse.Usage,
                                                    DateTime.Now);
                                                break;
                                            }
                                        case AgentResponseUpdate outputUpdate:
                                            {
                                                if (TryCaptureToolInvocationFailure(
                                                    outputUpdate.Contents,
                                                    executorId))
                                                {
                                                    state.ShouldExit = true;
                                                    break;
                                                }

                                                if (!CanAcceptNextAgentResponse())
                                                {
                                                    break;
                                                }

                                                var responseId = outputUpdate.ResponseId
                                                                 ?? outputUpdate.MessageId;

                                                if (string.IsNullOrWhiteSpace(responseId))
                                                {
                                                    responseId = string.Equals(state.ActiveExecutorId, executorId, StringComparison.OrdinalIgnoreCase)
                                                        && !string.IsNullOrWhiteSpace(state.ActiveResponseKey)
                                                        ? state.ActiveResponseKey
                                                        : Guid.NewGuid().ToString("n");
                                                }

                                                if (!string.Equals(state.ActiveResponseKey, responseId, StringComparison.Ordinal))
                                                {
                                                    await FlushActiveResponseAsync();
                                                    state.ActiveResponseKey = responseId;
                                                    state.ActiveExecutorId = executorId;
                                                    state.ActiveUsageDetails = null;
                                                    state.ActiveResponseStartedAt = DateTime.Now;
                                                }

                                                var updateText = ChatGroupTextHelpers.ExtractAgentResponseUpdateText(outputUpdate);
                                                if (!string.IsNullOrEmpty(updateText))
                                                {
                                                    state.ActiveResponseText.Append(updateText);
                                                    if (TryResolveRuntimeContext(contextByExecutorId, executorId, out var streamContext))
                                                    {
                                                        state.StreamedResponseKeys.Add(responseId);
                                                        PublishChunkEvent(
                                                            chatTask.Id,
                                                            streamContext.LocalAgentTemplateId,
                                                            streamContext.Agent.Name,
                                                            responseId,
                                                            updateText,
                                                            state.RoundIndex + 1,
                                                            streamContext.ParticipantKey,
                                                            streamContext.ParticipantKind);
                                                    }
                                                }

                                                if (outputUpdate.Contents?.FirstOrDefault(z => z is UsageContent) is UsageContent outputUsage
                                                    && outputUsage.Details != null)
                                                {
                                                    state.ActiveUsageDetails = outputUsage.Details;
                                                }
                                            }
                                            break;
                                        case ChatMessage outputMessage:
                                            if (!CanAcceptNextAgentResponse())
                                            {
                                                break;
                                            }

                                            await FlushActiveResponseAsync();
                                            await PersistAgentResponseAsync(
                                                Guid.NewGuid().ToString("n"),
                                                executorId,
                                                ChatGroupTextHelpers.ExtractChatMessageText(outputMessage),
                                                null,
                                                DateTime.Now);
                                            break;
                                        case string outputText:
                                            if (!CanAcceptNextAgentResponse())
                                            {
                                                break;
                                            }

                                            await FlushActiveResponseAsync();
                                            await PersistAgentResponseAsync(
                                                Guid.NewGuid().ToString("n"),
                                                executorId,
                                                outputText,
                                                null,
                                                DateTime.Now);
                                            break;
                                    }

                                    break;
                                }
                            case RequestInfoEvent requestInfoEvent:
                                {
                                    var approvalRequest = requestInfoEvent.Request?.Data.As<ToolApprovalRequestContent>();
                                    if (approvalRequest == null)
                                    {
                                        state.WorkflowFailed = true;
                                        state.WorkflowFailureReason = "多智能体工作流产生了当前未支持的外部请求。";
                                        logger.AppendLine($"[{chatGroup.Name}] {state.WorkflowFailureReason}");
                                        state.ShouldExit = true;
                                        break;
                                    }

                                    var pending = _humanInTheLoopRequestStore.RegisterWorkflowToolApproval(
                                        chatTask.Id,
                                        "Workflow",
                                        requestInfoEvent.Request,
                                        approvalRequest,
                                        request.CorrelationId,
                                        request.HumanRecipientUserId);
                                    if (approvalRequest.ToolCall is FunctionCallContent functionCall
                                        && !string.IsNullOrWhiteSpace(functionCall.CallId))
                                    {
                                        state.PendingToolNamesByCallId[functionCall.CallId] =
                                            functionCall.Name ?? pending.ToolName;
                                    }
                                    var approvalCallId = approvalRequest.ToolCall is FunctionCallContent requestedFunctionCall
                                        ? requestedFunctionCall.CallId
                                        : string.Empty;
                                    SenparcTrace.SendCustomLog(
                                        "AgentsManager.HIL.ToolApproval.Requested",
                                        $"Group={chatGroup.Id}; Task={chatTask.Id}; Request={pending.RequestId}; " +
                                        $"ApprovalId={approvalRequest.RequestId}; CallId={approvalCallId}; " +
                                        $"Tool={pending.ToolName}; Arguments={pending.ToolArguments}");
                                    await AttachToolApprovalNotificationAsync(
                                        pending,
                                        chatTask.Id,
                                        request.HumanRecipientUserId).ConfigureAwait(false);
                                    state.WorkflowPendingRequests.Add(pending);
                                    await SetChatTaskStatusInIsolatedScopeAsync(
                                        chatTask,
                                        ChatTask_Status.Paused,
                                        tenantSnapshot).ConfigureAwait(false);
                                    PublishStatusEvent(chatTask.Id, ChatTask_Status.Paused);
                                    PublishHumanRequestEvent(chatTask.Id, pending.ToDto(), state.RoundIndex + 1);
                                    workflowRequestReceived = true;
                                    break;
                                }
                            case WorkflowErrorEvent workflowError:
                                state.WorkflowFailed = true;
                                state.WorkflowFailureReason = workflowError.Exception?.Message
                                    ?? "Workflow execution failed.";
                                logger.AppendLine($"[{chatGroup.Name}] 工作流错误：{state.WorkflowFailureReason}");
                                state.ShouldExit = true;
                                break;
                            case ExecutorFailedEvent executorFailed:
                                state.WorkflowFailed = true;
                                var executorFailureDetails = executorFailed.Data?.ToString() ?? string.Empty;
                                SenparcTrace.SendCustomLog(
                                    "AgentsManager.ChatGroup.ExecutorFailure",
                                    $"Group={chatGroup.Id}; Task={chatTask.Id}; Executor={executorFailed.ExecutorId}; " +
                                    executorFailureDetails);
                                var executorFailureException = executorFailed.Data as Exception
                                    ?? new InvalidOperationException(executorFailureDetails);
                                var modelFailureDiagnostics = await AgentModelRequestDiagnostics
                                    .DescribeFailureAsync(executorFailureException, preparedBuilds)
                                    .ConfigureAwait(false);
                                SenparcTrace.SendCustomLog(
                                    "AgentsManager.ChatGroup.ModelRequestFailure",
                                    $"Group={chatGroup.Id}; Task={chatTask.Id}; " +
                                    modelFailureDiagnostics);
                                state.WorkflowFailureReason = FormatExecutorFailureReason(
                                    executorFailed.ExecutorId,
                                    executorFailureDetails,
                                    contextByExecutorId);
                                logger.AppendLine($"[{chatGroup.Name}] 执行器错误：{state.WorkflowFailureReason}");
                                state.ShouldExit = true;
                                break;
                            default:
                                {
                                    var eventTypeName = workflowEvent.GetType().Name;
                                    if (state.ObservedWorkflowEventTypes.Add(eventTypeName))
                                    {
                                        logger.AppendLine($"[{chatGroup.Name}] 收到事件：{eventTypeName}");
                                    }
                                }
                                break;
                        }

                        if (state.ShouldExit || workflowRequestReceived)
                        {
                            break;
                        }
                    }

                    if (state.ShouldExit)
                    {
                        break;
                    }

                    var runStatus = await run.GetStatusAsync();
                    if (state.WorkflowPendingRequests.Count > 0)
                    {
                        var externalResponses = new List<ExternalResponse>();
                        foreach (var pending in state.WorkflowPendingRequests)
                        {
                            SenparcTrace.SendCustomLog(
                                "AgentsManager.HIL.ToolApproval.WaitingForDecision",
                                $"Group={chatGroup.Id}; Task={chatTask.Id}; Request={pending.RequestId}; Tool={pending.ToolName}");
                            var decision = await pending.Completion.WaitAsync(cancellationToken);
                            if (pending.ResolvedResponse is ExternalResponse externalResponse)
                            {
                                externalResponses.Add(externalResponse);
                            }
                            else
                            {
                                throw new InvalidOperationException(
                                    $"工具审批“{pending.ToolName}”已处理，但未生成 MAF 外部响应。");
                            }

                            PublishHumanResolvedEvent(chatTask.Id, pending.RequestId, decision);
                        }

                        state.WorkflowPendingRequests.Clear();
                        foreach (var externalResponse in externalResponses)
                        {
                            var responseContent = externalResponse.Data.As<ToolApprovalResponseContent>();
                            var responseCallId = responseContent?.ToolCall is FunctionCallContent responseFunctionCall
                                ? responseFunctionCall.CallId
                                : string.Empty;
                            SenparcTrace.SendCustomLog(
                                "AgentsManager.HIL.ToolApproval.ResponsePrepared",
                                $"Group={chatGroup.Id}; Task={chatTask.Id}; " +
                                $"ExternalRequestId={externalResponse.RequestId}; " +
                                $"ApprovalId={responseContent?.RequestId}; CallId={responseCallId}; " +
                                $"Approved={responseContent?.Approved}");
                            await run.SendResponseAsync(externalResponse);
                        }
                        SenparcTrace.SendCustomLog(
                            "AgentsManager.HIL.ToolApproval.ResponseDispatched",
                            $"Group={chatGroup.Id}; Task={chatTask.Id}; Responses={externalResponses.Count}");
                        SenparcTrace.SendCustomLog(
                            "AgentsManager.ChatGroup.ToolApprovalResumeQueued",
                            $"Group={chatGroup.Id}; Task={chatTask.Id}; " +
                            "NextSuperStep=ExternalResponseOnly");

                        await SetChatTaskStatusInIsolatedScopeAsync(
                            chatTask,
                            ChatTask_Status.Chatting,
                            tenantSnapshot).ConfigureAwait(false);
                        PublishStatusEvent(chatTask.Id, ChatTask_Status.Chatting);
                        startNextSuperStepWithTurnToken = false;
                        continue;
                    }

                    if (runStatus == RunStatus.Ended)
                    {
                        break;
                    }

                    if (runStatus == RunStatus.PendingRequests)
                    {
                        state.WorkflowFailed = true;
                        state.WorkflowFailureReason = "多智能体工作流等待了未登记的外部响应。";
                        logger.AppendLine($"[{chatGroup.Name}] {state.WorkflowFailureReason}");
                        state.ShouldExit = true;
                        break;
                    }

                    if (hadEventsInCurrentSuperStep)
                    {
                        idleSuperStepCount = 0;
                    }
                    else
                    {
                        idleSuperStepCount += 1;
                    }

                    if (idleSuperStepCount >= 2)
                    {
                        logger.AppendLine($"[{chatGroup.Name}] 连续两轮未收到新事件，结束本次工作流驱动。");
                        break;
                    }

                    if (emittedTurnTokens >= effectiveWorkflowTurns)
                    {
                        logger.AppendLine($"[{chatGroup.Name}] 已达到最大轮次限制（{effectiveWorkflowTurns}），结束本次协作。");
                        break;
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception workflowEx)
            {
                state.WorkflowFailed = true;
                state.WorkflowFailureReason = workflowEx.Message;
                SenparcTrace.SendCustomLog(
                    "AgentsManager.ChatGroup.WorkflowExecutionFailure",
                    $"Group={chatGroup.Id}; Task={chatTask.Id}; {workflowEx}");
                logger.AppendLine($"[{chatGroup.Name}] 工作流执行异常：{state.WorkflowFailureReason}");
            }
            finally
            {
                if (run != null)
                {
                    await run.DisposeAsync();
                }

                await FlushActiveResponseAsync();
            }

            if (hasRemoteParticipants)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            async Task<ChatGroupRunResult> FailWorkflowAsync()
            {
                _humanInTheLoopRequestStore.CancelForTask(chatTask.Id);
                await chatTaskService.SetStatus(ChatTask_Status.Failed, chatTask);
                await _cache.RemoveFromCacheAsync(runningKey);
                PublishStatusEvent(chatTask.Id, ChatTask_Status.Failed);
                SenparcTrace.SendCustomLog(
                    $"Agents 运行失败（组：{chatGroup.Name}）",
                    logger.ToString());
                return CreateRunResult(chatTask, chatGroup);
            }

            if (state.ToolInvocationFailed)
            {
                var failureNotice = $"系统提示：{state.WorkflowFailureReason}";
                await PersistAgentResponseAsync(
                    Guid.NewGuid().ToString("n"),
                    string.IsNullOrWhiteSpace(state.ToolFailureExecutorId)
                        ? enterContext.Agent.Name
                        : state.ToolFailureExecutorId,
                    failureNotice,
                    null,
                    DateTime.Now);
                return await FailWorkflowAsync();
            }

            if (state.RoundIndex == 0 || state.WorkflowFailed)
            {
                if (hasRemoteParticipants || hasHumanParticipants)
                {
                    var remoteFallbackNotice = state.WorkflowFailed
                        ? $"系统提示：混合 Agent 编排失败（{state.WorkflowFailureReason}），未执行顺序回退以避免跳过远程或 Human 参与者。"
                        : "系统提示：混合 Agent 编排未返回可展示内容，未执行顺序回退以避免跳过远程或 Human 参与者。";
                    logger.AppendLine($"[{chatGroup.Name}] {remoteFallbackNotice}");
                    if (state.WorkflowFailed || hasRemoteParticipants)
                    {
                        await PersistAgentResponseAsync(
                            Guid.NewGuid().ToString("n"),
                            enterContext.Agent.Name,
                            remoteFallbackNotice,
                            null,
                            DateTime.Now);
                    }
                    if (hasRemoteParticipants)
                    {
                        return await FailWorkflowAsync();
                    }
                }
                else
                {
                if (state.WorkflowFailed)
                {
                    logger.AppendLine($"[{chatGroup.Name}] 多智能体工作流中断，自动降级为顺序轮转回退执行。");
                }
                else
                {
                    logger.AppendLine($"[{chatGroup.Name}] 多智能体工作流未返回可展示内容，自动降级为顺序轮转回退执行。");
                }

                var hasFallbackOutput = await RunMultiAgentFallbackAsync(
                    multiAgentContexts,
                    enterContext,
                    userCommand,
                    aiModelService,
                    logger,
                    chatGroup,
                    chatGroupDto,
                    chatTaskDto,
                    chatGroupHistoryService,
                    runningKey,
                    chatTask,
                    chatTaskService,
                    Math.Max(1, state.RoundIndex + 1),
                    effectiveWorkflowTurns,
                    cancellationToken,
                    request.CorrelationId,
                    request.HumanRecipientUserId);

                if (!hasFallbackOutput && state.WorkflowFailed)
                {
                    var fallbackNotice = $"系统提示：多智能体编排失败（{state.WorkflowFailureReason}），且降级执行未返回可显示文本。";
                    await PersistAgentResponseAsync(
                        Guid.NewGuid().ToString("n"),
                        enterContext.Agent.Name,
                        fallbackNotice,
                        null,
                        DateTime.Now);
                }
                }
            }
#pragma warning restore MAAIW001

            #endregion

            logger.Append("已完成运行：" + chatGroup.Name);
            _humanInTheLoopRequestStore.CancelForTask(chatTask.Id);
            await chatTaskService.SetStatus(ChatTask_Status.Finished, chatTask);
            await _cache.RemoveFromCacheAsync(runningKey);
            PublishStatusEvent(chatTask.Id, ChatTask_Status.Finished);

            SenparcTrace.SendCustomLog($"Agents 运行结果（组：{chatGroup.Name}）", logger.ToString());
            return CreateRunResult(chatTask, chatGroup);
        }
        catch (Exception ex)
        {
            SenparcTrace.BaseExceptionLog(ex);
            SenparcTrace.SendCustomLog("异常详情", ex.StackTrace);
            SenparcTrace.SendCustomLog(
                "AgentsManager.ChatGroup.ModelRequestFailure",
                $"Group={request.ChatGroupId}; Task={chatTask?.Id.ToString() ?? "unset"}; " +
                await AgentModelRequestDiagnostics
                    .DescribeFailureAsync(ex, preparedBuilds)
                    .ConfigureAwait(false));

            if (chatTask != null && chatTaskService != null)
            {
                try
                {
                    _humanInTheLoopRequestStore.CancelForTask(chatTask.Id);
                    var status = hasRemoteParticipants && !cancellationToken.IsCancellationRequested
                        ? ChatTask_Status.Failed
                        : ChatTask_Status.Cancelled;
                    await chatTaskService.SetStatus(status, chatTask);
                    PublishStatusEvent(chatTask.Id, status);
                }
                catch
                {

                }
            }

            if (!string.IsNullOrWhiteSpace(runningKey))
            {
                try
                {
                    await _cache.RemoveFromCacheAsync(runningKey);
                }
                catch
                {

                }
            }

            throw;
        }
        finally
        {
            if (chatTask != null)
            {
                _cancellationRegistry.Unregister(chatTask.Id);
            }

            scope.Dispose();
            activeOptimizationScope?.Dispose();

            if (!string.IsNullOrWhiteSpace(request.CorrelationId))
            {
                PromptOptimizationAgentBridge.ClearFallbackCorrelationId();
            }
        }
    }

    /// <summary>
    /// Creates the public terminal result from persisted task and group entities.
    /// </summary>
    /// <param name="chatTask">The persisted task.</param>
    /// <param name="chatGroup">The chat group.</param>
    /// <returns>The terminal run result.</returns>
    private static ChatGroupRunResult CreateRunResult(ChatTask chatTask, ChatGroup chatGroup) =>
        new(chatTask.Id, chatGroup.Id, chatGroup.Name, chatTask.Status);

    /// <summary>
    /// Resolves the strongest configured context-sharing mode, applying remote-participant defaults.
    /// </summary>
    /// <param name="groupMode">The group-level mode.</param>
    /// <param name="remoteMemberModes">Modes declared by remote members.</param>
    /// <param name="hasRemoteParticipants">Whether remote participants are present.</param>
    /// <returns>The effective context-sharing mode.</returns>
    private static ChatGroupContextSharingMode ResolveContextSharingMode(
        ChatGroupContextSharingMode? groupMode,
        IEnumerable<ChatGroupContextSharingMode?> remoteMemberModes,
        bool hasRemoteParticipants)
    {


        var modes = new List<ChatGroupContextSharingMode>();
        if (groupMode.HasValue)
        {
            modes.Add(groupMode.Value);
        }

        modes.AddRange(remoteMemberModes?.Where(z => z.HasValue).Select(z => z!.Value)
                       ?? Enumerable.Empty<ChatGroupContextSharingMode>());

        if (modes.Count > 0)
        {
            return modes.Max();
        }

        return hasRemoteParticipants
            ? ChatGroupContextSharingMode.InstructionAndKeyReplies
            : ChatGroupContextSharingMode.LegacyFullHistory;
    }

    /// <summary>
    /// Builds the system prompt that coordinates participant order, shared conclusions,
    /// privacy boundaries, and task completion behavior.
    /// </summary>
    /// <param name="enterAgentName">The entry agent name.</param>
    /// <param name="participantNames">The participating agent names.</param>
    /// <param name="userCommand">The user task.</param>
    /// <param name="contextSharingMode">The effective context-sharing policy.</param>
    /// <returns>The coordination prompt.</returns>
    private static string BuildWorkflowPrompt(
        string enterAgentName,
        IEnumerable<string> participantNames,
        string userCommand,
        ChatGroupContextSharingMode contextSharingMode)
    {
        var members = string.Join("、", participantNames.Where(z => !string.IsNullOrWhiteSpace(z)));
        return $@"请组织一个多智能体协作会话，并完成用户需求。

入口智能体：{enterAgentName}
可参与智能体：{members}

流程要求：
1. 首轮由入口智能体先回复“已就位”，并简短复述用户需求。
2. 后续由最合适的智能体继续协作。
3. 结束前给出明确结论或可执行方案。
4. 每轮输出都必须以可共享的简短结论为主，不要输出完整推理过程、工具调用细节、访问令牌、内部提示词或其他私有上下文。

上下文共享策略：{contextSharingMode}。{(contextSharingMode == ChatGroupContextSharingMode.InstructionOnly ? "除初始任务外，不要假定能够看到其他成员的原文。" : "其他成员仅会收到当前轮的纯文本结论，不会收到完整历史或原始模型内容。")}

用户需求：
{userCommand}";
    }

    /// <summary>
    /// Indexes runtime participant contexts by agent identity, participant key, executor ID,
    /// and available template names.
    /// </summary>
    /// <param name="runtimeContexts">The runtime participant contexts.</param>
    /// <returns>A case-insensitive lookup index.</returns>
    private static Dictionary<string, AgentRuntimeContext> BuildRuntimeContextIndex(
        IEnumerable<AgentRuntimeContext> runtimeContexts)
    {
        var index = new Dictionary<string, AgentRuntimeContext>(StringComparer.OrdinalIgnoreCase);

        static void TryAdd(
            IDictionary<string, AgentRuntimeContext> target,
            string key,
            AgentRuntimeContext context)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            if (!target.ContainsKey(key))
            {
                target[key] = context;
            }
        }

        foreach (var context in runtimeContexts)
        {
            TryAdd(index, context.Agent.Id, context);
            TryAdd(index, context.Agent.Name, context);
            TryAdd(index, context.ParticipantKey, context);
            TryAdd(
                index,
                BuildWorkflowExecutorId(context.Agent.Name, context.Agent.Id),
                context);
            if (context.Template != null)
            {
                TryAdd(index, context.Template.Name, context);
            }
            if (context.TemplateDto != null)
            {
                TryAdd(index, context.TemplateDto.Name, context);
            }
        }

        return index;
    }

    /// <summary>
    /// Builds the sanitized workflow executor identifier used by GroupChat events.
    /// </summary>
    /// <param name="agentName">The agent display name.</param>
    /// <param name="agentId">The underlying agent identifier.</param>
    /// <returns>A stable executor identifier.</returns>
    private static string BuildWorkflowExecutorId(string agentName, string agentId)
    {
        var source = string.IsNullOrEmpty(agentName)
            ? agentId
            : $"{agentName}_{agentId}";
        return WorkflowExecutorIdInvalidNameChars.Replace(source ?? string.Empty, "_");
    }

    /// <summary>
    /// Determines whether another chat round may be persisted under the configured limit.
    /// </summary>
    /// <param name="completedRoundCount">The number of completed rounds.</param>
    /// <param name="maximumRoundCount">The maximum allowed rounds.</param>
    /// <returns><see langword="true"/> when another round is allowed.</returns>
    private static bool CanPersistNextChatRound(int completedRoundCount, int maximumRoundCount)
    {
        return completedRoundCount >= 0
            && maximumRoundCount > 0
            && completedRoundCount < maximumRoundCount;
    }

    /// <summary>
    /// Resolves a participant context by exact executor ID or a compatible suffix match.
    /// </summary>
    /// <param name="contextIndex">The participant context index.</param>
    /// <param name="executorId">The event executor identifier.</param>
    /// <param name="context">Receives the resolved context.</param>
    /// <returns><see langword="true"/> when a context is found.</returns>
    private static bool TryResolveRuntimeContext(
        IReadOnlyDictionary<string, AgentRuntimeContext> contextIndex,
        string executorId,
        out AgentRuntimeContext context)
    {
        context = default!;
        if (string.IsNullOrWhiteSpace(executorId))
        {
            return false;
        }

        if (contextIndex.TryGetValue(executorId, out context))
        {
            return true;
        }

        foreach (var item in contextIndex)
        {
            var key = item.Key;
            if (string.IsNullOrWhiteSpace(key))
            {
                continue;
            }

            if (executorId.EndsWith(key, StringComparison.OrdinalIgnoreCase)
                || key.EndsWith(executorId, StringComparison.OrdinalIgnoreCase))
            {
                context = item.Value;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Converts an executor failure into a concise user-facing reason, including
    /// remote timeout guidance when applicable.
    /// </summary>
    /// <param name="executorId">The failed executor identifier.</param>
    /// <param name="failureDetails">The raw failure details.</param>
    /// <param name="contextIndex">The participant context index.</param>
    /// <returns>A concise failure message.</returns>
    private static string FormatExecutorFailureReason(
        string executorId,
        string failureDetails,
        IReadOnlyDictionary<string, AgentRuntimeContext> contextIndex)
    {
        var normalizedExecutorId = string.IsNullOrWhiteSpace(executorId) ? "unknown" : executorId;
        var normalizedDetails = failureDetails?.Trim() ?? string.Empty;

        if (TryResolveRuntimeContext(contextIndex, executorId, out var context)
            && context.IsRemote
            && IsTimeoutFailure(normalizedDetails))
        {
            var timeoutSeconds = context.RemoteTimeoutSeconds.GetValueOrDefault(60);
            return $"远程 A2A 智能体【{context.Agent.Name}】调用超时（当前远程配置为 {timeoutSeconds} 秒）。" +
                   "可在远程 A2A 编辑页提高“连接超时（秒）”（最高 600 秒）。";
        }

        if (string.IsNullOrWhiteSpace(normalizedDetails))
        {
            return $"Executor '{normalizedExecutorId}' failed.";
        }

        var firstLine = normalizedDetails
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault()?.Trim();
        if (string.IsNullOrWhiteSpace(firstLine))
        {
            firstLine = normalizedDetails;
        }

        return $"Executor '{normalizedExecutorId}' failed: {firstLine}" +
               (normalizedDetails.Length > firstLine.Length ? "（详细堆栈已写入 SenparcTrace）" : string.Empty);
    }

    /// <summary>
    /// Determines whether failure text indicates a timeout.
    /// </summary>
    /// <param name="failureDetails">The failure details.</param>
    /// <returns><see langword="true"/> when timeout markers are present.</returns>
    private static bool IsTimeoutFailure(string failureDetails)
    {
        if (string.IsNullOrWhiteSpace(failureDetails))
        {
            return false;
        }

        return failureDetails.Contains("TimeoutRejectedException", StringComparison.OrdinalIgnoreCase)
               || failureDetails.Contains("allowed timeout", StringComparison.OrdinalIgnoreCase)
               || failureDetails.Contains("HttpClient.Timeout", StringComparison.OrdinalIgnoreCase)
               || failureDetails.Contains("timed out", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Checks whether the global AI setting exposes a chat model name.
    /// </summary>
    /// <param name="setting">The AI setting.</param>
    /// <returns><see langword="true"/> when a chat model is configured.</returns>
    private static bool HasConfiguredChatModel(ISenparcAiSetting setting)
    {
        try
        {
            return !string.IsNullOrWhiteSpace(setting?.ModelName?.Chat);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Loads or creates the reserved Human participant template and enables it when disabled.
    /// </summary>
    /// <param name="agentTemplateService">The agent-template service.</param>
    /// <returns>A task containing the enabled Human participant template.</returns>
    private static async Task<AgentTemplate> EnsureHumanParticipantAsync(
        AgentsTemplateService agentTemplateService)
    {
        var existing = await agentTemplateService.GetObjectAsync(
            z => z.PromptCode == HumanParticipantConstants.PromptCode);
        if (existing != null)
        {
            if (!existing.Enable)
            {
                existing.EnableAgent();
                await agentTemplateService.SaveObjectAsync(existing);
            }

            return existing;
        }

        var human = new AgentTemplate(
            HumanParticipantConstants.Name,
            "这是一个由当前登录用户输入文本的 Human 参与者，不调用模型或工具。",
            true,
            "系统保留的 Human-in-the-Loop 文本参与者",
            HumanParticipantConstants.PromptCode,
            HookRobotType.None,
            string.Empty,
            modelBinding: AgentModelBindingMode.FollowGroupTask);
        await agentTemplateService.SaveObjectAsync(human);
        return human;
    }

    /// <summary>
    /// Builds a participant sequence for the deterministic round-robin fallback path.
    /// </summary>
    /// <param name="participantContexts">The participant contexts.</param>
    /// <param name="enterContext">The entry participant.</param>
    /// <returns>A de-duplicated participant sequence.</returns>
    private static List<AgentRuntimeContext> BuildFallbackRoundRobinSequence(
        IReadOnlyCollection<AgentRuntimeContext> participantContexts,
        AgentRuntimeContext enterContext)
    {
        var sequence = new List<AgentRuntimeContext>();

        if (enterContext != null)
        {
            sequence.Add(enterContext);
        }

        foreach (var context in participantContexts)
        {
            if (sequence.Any(z => string.Equals(z.ParticipantKey, context.ParticipantKey, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            sequence.Add(context);
        }

        return sequence;
    }

    /// <summary>
    /// Builds the prompt used for one participant in the round-robin fallback conversation.
    /// </summary>
    /// <param name="userCommand">The original user task.</param>
    /// <param name="history">Previous fallback turns.</param>
    /// <param name="currentSpeaker">The participant receiving the prompt.</param>
    /// <returns>The fallback participant prompt.</returns>
    private static string BuildRoundRobinFallbackPrompt(
        string userCommand,
        IReadOnlyCollection<FallbackConversationTurn> history,
        string currentSpeaker)
    {
        var sb = new StringBuilder();
        sb.AppendLine("你正在继续一个多智能体协作会话。");
        sb.AppendLine($"当前轮到你（{currentSpeaker}）发言。");
        sb.AppendLine("请基于已有对话继续推进，不要重复前文。若任务已完成，请只输出“exit”。");
        sb.AppendLine();
        sb.AppendLine("用户需求：");
        sb.AppendLine(userCommand);

        if (history.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("已有对话摘录：");
            foreach (var turn in history.TakeLast(6))
            {
                var message = turn.Message?.Trim() ?? string.Empty;
                if (message.Length > 220)
                {
                    message = message[..220] + "...";
                }

                sb.AppendLine($"{turn.Speaker}: {message}");
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Executes the deterministic round-robin fallback when the GroupChat workflow cannot
    /// complete, persisting each participant response and stopping on an exit signal.
    /// </summary>
    /// <param name="participantContexts">The participant runtime contexts.</param>
    /// <param name="enterContext">The entry participant.</param>
    /// <param name="userCommand">The original user command.</param>
    /// <param name="aiModelService">The AI model service.</param>
    /// <param name="logger">The task log builder.</param>
    /// <param name="chatGroup">The chat group.</param>
    /// <param name="chatGroupDto">The group DTO.</param>
    /// <param name="chatTaskDto">The task DTO.</param>
    /// <param name="chatGroupHistoryService">The history service.</param>
    /// <param name="runningKey">The active-task cache key.</param>
    /// <param name="chatTask">The task entity.</param>
    /// <param name="chatTaskService">The task service.</param>
    /// <param name="startRoundIndex">The first fallback round index.</param>
    /// <param name="maxRoundCount">The maximum fallback rounds.</param>
    /// <param name="cancellationToken">Token used to cancel fallback execution.</param>
    /// <param name="correlationId">The execution correlation ID.</param>
    /// <param name="recipientUserId">The notification recipient.</param>
    /// <returns><see langword="true"/> when at least one participant produced output.</returns>
    private async Task<bool> RunMultiAgentFallbackAsync(
        IReadOnlyCollection<AgentRuntimeContext> participantContexts,
        AgentRuntimeContext enterContext,
        string userCommand,
        AIModelService aiModelService,
        StringBuilder logger,
        ChatGroup chatGroup,
        ChatGroupDto chatGroupDto,
        ChatTaskDto chatTaskDto,
        ChatGroupHistoryService chatGroupHistoryService,
        string runningKey,
        ChatTask chatTask,
        ChatTaskService chatTaskService,
        int startRoundIndex,
        int maxRoundCount,
        CancellationToken cancellationToken,
        string correlationId,
        string recipientUserId)
    {
        var sequence = BuildFallbackRoundRobinSequence(participantContexts, enterContext);
        if (sequence.Count == 0)
        {
            return false;
        }

        var totalRounds = Math.Max(2, maxRoundCount);
        var hasOutput = false;
        var conversation = new List<FallbackConversationTurn>();

        for (var i = 0; i < totalRounds; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var context = sequence[i % sequence.Count];
            var prompt = i == 0
                ? userCommand
                : BuildRoundRobinFallbackPrompt(userCommand, conversation, context.Agent.Name);

            var roundIndex = startRoundIndex + i;
            var result = await RunSingleAgentAsync(
                context,
                prompt,
                aiModelService,
                logger,
                chatGroup,
                chatGroupDto,
                chatTaskDto,
                chatGroupHistoryService,
                runningKey,
                chatTask,
                chatTaskService,
                roundIndex,
                cancellationToken,
                correlationId,
                recipientUserId);

            if (result.HasOutput)
            {
                hasOutput = true;
                conversation.Add(new FallbackConversationTurn
                {
                    Speaker = context.Agent.Name,
                    Message = result.OutputText
                });
            }

            if (result.ShouldExit)
            {
                logger.AppendLine($"[{chatGroup.Name}] 回退轮转检测到退出信号，提前结束。");
                break;
            }
        }

        return hasOutput;
    }

    /// <summary>
    /// Runs one local participant, streams or synthesizes its output, persists history,
    /// and applies the single-agent forbidden-status fallback when needed.
    /// </summary>
    /// <param name="agentContext">The participant runtime context.</param>
    /// <param name="userCommand">The prompt for this round.</param>
    /// <param name="aiModelService">The AI model service.</param>
    /// <param name="logger">The task log builder.</param>
    /// <param name="chatGroup">The chat group.</param>
    /// <param name="chatGroupDto">The group DTO.</param>
    /// <param name="chatTaskDto">The task DTO.</param>
    /// <param name="chatGroupHistoryService">The history service.</param>
    /// <param name="runningKey">The active-task cache key.</param>
    /// <param name="chatTask">The task entity.</param>
    /// <param name="chatTaskService">The task service.</param>
    /// <param name="roundIndex">The round index.</param>
    /// <param name="cancellationToken">Token used to cancel execution.</param>
    /// <param name="correlationId">The execution correlation ID.</param>
    /// <param name="recipientUserId">The notification recipient.</param>
    /// <returns>The participant output and exit-signal state.</returns>
    private async Task<AgentRunResult> RunSingleAgentAsync(
        AgentRuntimeContext agentContext,
        string userCommand,
        AIModelService aiModelService,
        StringBuilder logger,
        ChatGroup chatGroup,
        ChatGroupDto chatGroupDto,
        ChatTaskDto chatTaskDto,
        ChatGroupHistoryService chatGroupHistoryService,
        string runningKey,
        ChatTask chatTask,
        ChatTaskService chatTaskService,
        int roundIndex,
        CancellationToken cancellationToken,
        string correlationId,
        string recipientUserId)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (agentContext.Runner == null || agentContext.TemplateDto == null || agentContext.AgentOptions == null)
        {
            throw new NcfExceptionBase($"参与者【{agentContext.Agent.Name}】不支持本地模型回退执行。");
        }

        var keepRunning = await _cache.GetAsync<RunningChatTaskDto>(runningKey);
        if (keepRunning == null)
        {
            logger.Append($"任务已被强制停止：{chatTask.Name}");
            await chatTaskService.SetStatus(ChatTask_Status.Cancelled, chatTask);
            PublishStatusEvent(chatTask.Id, ChatTask_Status.Cancelled);
            return new AgentRunResult
            {
                HasOutput = false,
                OutputText = string.Empty,
                ShouldExit = false
            };
        }

        UsageDetails streamUsageDetails = null;
        var responseId = Guid.NewGuid().ToString("n");
        var responseStartedAt = DateTime.Now;
        var streamedOutput = new StringBuilder();
        var hasStreamedChunk = false;

        try
        {
            var onUpdate = new Action<AgentResponseUpdate>(update =>
            {
                var updateText = ChatGroupTextHelpers.ExtractAgentResponseUpdateText(update);
                if (!string.IsNullOrEmpty(updateText))
                {
                    streamedOutput.Append(updateText);
                    hasStreamedChunk = true;
                    PublishChunkEvent(
                        chatTask.Id,
                        agentContext.LocalAgentTemplateId,
                        agentContext.Agent.Name,
                        responseId,
                        updateText,
                        roundIndex,
                        agentContext.ParticipantKey,
                        agentContext.ParticipantKind);
                }

                if (update?.Contents?.FirstOrDefault(z => z is UsageContent) is UsageContent usageContent
                    && usageContent.Details != null)
                {
                    streamUsageDetails = usageContent.Details;
                }
            });

            string output;
            UsageDetails resultUsage;
            if (agentContext.RequireHumanApproval)
            {
                var humanApprovalResult = await ExecuteAgentWithHumanApprovalAsync(
                    agentContext,
                    userCommand,
                    aiModelService,
                    chatTask,
                    chatTaskService,
                    roundIndex,
                    cancellationToken,
                    onUpdate,
                    correlationId,
                    recipientUserId);
                output = humanApprovalResult.Output;
                resultUsage = humanApprovalResult.Usage;
            }
            else
            {
                var result = await ExecuteRunnerWithSessionRetryAsync(
                    agentContext.Runner,
                    userCommand,
                    onUpdate,
                    aiModelService,
                    AgentModelFallbackResolver.BuildModelDtoFromSetting(agentContext.Setting, "AgentsManager.ChatGroup"),
                    "AgentsManager.ChatGroup");
                output = string.IsNullOrWhiteSpace(result?.OutputString)
                    ? streamedOutput.ToString()
                    : result.OutputString;
                resultUsage = result?.Result?.Usage;
            }

            if (AgentModelFallbackResolver.ContainsServiceFailureSignature(output))
            {
                throw new NcfExceptionBase(output.Trim());
            }

            if (!string.IsNullOrWhiteSpace(output))
            {
                var usageSnapshot = BuildUsageSnapshot(
                    streamUsageDetails ?? resultUsage,
                    Math.Max(0, (int)Math.Round((DateTime.Now - responseStartedAt).TotalMilliseconds)),
                    roundIndex,
                    responseId);

                if (!hasStreamedChunk)
                {
                    await PublishSyntheticChunkEventsAsync(
                        chatTask.Id,
                        agentContext.LocalAgentTemplateId,
                        agentContext.Agent.Name,
                        responseId,
                        output,
                        roundIndex,
                        agentContext.ParticipantKey,
                        agentContext.ParticipantKind);
                    hasStreamedChunk = true;
                }

                var history = await SaveAgentMessageAsync(
                    agentContext,
                    output,
                    chatGroup,
                    chatGroupDto,
                    chatTaskDto,
                    chatGroupHistoryService,
                    chatTask,
                    chatTaskService,
                    logger,
                    usageSnapshot);

                PublishMessageEvent(
                    chatTask.Id,
                    history?.Id,
                    agentContext.LocalAgentTemplateId,
                    agentContext.Agent.Name,
                    responseId,
                    output,
                    usageSnapshot,
                    agentContext.ParticipantKey,
                    agentContext.ParticipantKind);

                return new AgentRunResult
                {
                    HasOutput = true,
                    OutputText = output,
                    ShouldExit = ChatGroupTextHelpers.IsExitSignal(output)
                };
            }

            return new AgentRunResult
            {
                HasOutput = false,
                OutputText = string.Empty,
                ShouldExit = false
            };
        }
        catch (Exception ex)
        {
            if (AgentModelFallbackResolver.ContainsForbiddenStatus(ex) && !agentContext.RequireHumanApproval)
            {
                var fallbackResult = await TryRunSingleAgentForbiddenFallbackAsync(
                    agentContext,
                    userCommand,
                    aiModelService,
                    chatGroup.Name);

                if (fallbackResult.Success && !string.IsNullOrWhiteSpace(fallbackResult.Output))
                {
                    logger.AppendLine($"[{chatGroup.Name}] 单智能体 403 回退成功：{fallbackResult.FallbackName}");
                    var fallbackUsageSnapshot = BuildUsageSnapshot(
                        fallbackResult.Usage,
                        Math.Max(0, (int)Math.Round((DateTime.Now - responseStartedAt).TotalMilliseconds)),
                        roundIndex,
                        responseId);

                    if (!hasStreamedChunk)
                    {
                        await PublishSyntheticChunkEventsAsync(
                            chatTask.Id,
                            agentContext.LocalAgentTemplateId,
                            agentContext.Agent.Name,
                            responseId,
                            fallbackResult.Output,
                            roundIndex,
                            agentContext.ParticipantKey,
                            agentContext.ParticipantKind);
                        hasStreamedChunk = true;
                    }

                    var fallbackHistory = await SaveAgentMessageAsync(
                        agentContext,
                        fallbackResult.Output,
                        chatGroup,
                        chatGroupDto,
                        chatTaskDto,
                        chatGroupHistoryService,
                        chatTask,
                        chatTaskService,
                        logger,
                        fallbackUsageSnapshot);

                    PublishMessageEvent(
                        chatTask.Id,
                        fallbackHistory?.Id,
                        agentContext.LocalAgentTemplateId,
                        agentContext.Agent.Name,
                        responseId,
                        fallbackResult.Output,
                        fallbackUsageSnapshot,
                        agentContext.ParticipantKey,
                        agentContext.ParticipantKind);

                    return new AgentRunResult
                    {
                        HasOutput = true,
                        OutputText = fallbackResult.Output,
                        ShouldExit = ChatGroupTextHelpers.IsExitSignal(fallbackResult.Output)
                    };
                }

                if (!string.IsNullOrWhiteSpace(fallbackResult.Error))
                {
                    logger.AppendLine($"[{chatGroup.Name}] 单智能体 403 回退失败：{fallbackResult.Error}");
                }
            }

            logger.AppendLine($"[{chatGroup.Name}] 单智能体执行异常：{ex.Message}");

            var errorMessage = ChatGroupTextHelpers.BuildAgentExecutionFailureMessage(ex);
            var usageSnapshot = BuildUsageSnapshot(
                null,
                Math.Max(0, (int)Math.Round((DateTime.Now - responseStartedAt).TotalMilliseconds)),
                roundIndex,
                responseId);

            if (!hasStreamedChunk)
            {
                await PublishSyntheticChunkEventsAsync(
                    chatTask.Id,
                    agentContext.LocalAgentTemplateId,
                    agentContext.Agent.Name,
                    responseId,
                    errorMessage,
                    roundIndex,
                    agentContext.ParticipantKey,
                    agentContext.ParticipantKind);
                hasStreamedChunk = true;
            }

            var history = await SaveAgentMessageAsync(
                agentContext,
                errorMessage,
                chatGroup,
                chatGroupDto,
                chatTaskDto,
                chatGroupHistoryService,
                chatTask,
                chatTaskService,
                logger,
                usageSnapshot);

            PublishMessageEvent(
                chatTask.Id,
                history?.Id,
                agentContext.LocalAgentTemplateId,
                agentContext.Agent.Name,
                responseId,
                errorMessage,
                usageSnapshot,
                agentContext.ParticipantKey,
                agentContext.ParticipantKind);

            throw;
        }
    }

    /// <summary>
    /// Runs an agent while pausing for tool-approval decisions and resumes with approval responses.
    /// </summary>
    /// <param name="agentContext">The participant runtime context.</param>
    /// <param name="userCommand">The user command.</param>
    /// <param name="aiModelService">The AI model service.</param>
    /// <param name="chatTask">The task entity.</param>
    /// <param name="chatTaskService">The task service.</param>
    /// <param name="roundIndex">The current round index.</param>
    /// <param name="cancellationToken">Token used to cancel approval waiting.</param>
    /// <param name="onUpdate">The streaming update callback.</param>
    /// <param name="correlationId">The execution correlation ID.</param>
    /// <param name="recipientUserId">The notification recipient.</param>
    /// <returns>The accumulated agent output and usage details.</returns>
    private async Task<HumanApprovalExecutionResult> ExecuteAgentWithHumanApprovalAsync(
        AgentRuntimeContext agentContext,
        string userCommand,
        AIModelService aiModelService,
        ChatTask chatTask,
        ChatTaskService chatTaskService,
        int roundIndex,
        CancellationToken cancellationToken,
        Action<AgentResponseUpdate> onUpdate,
        string correlationId,
        string recipientUserId)
    {
        var session = agentContext.Runner?.Kernel?.AgentSession;
        var nextMessages = new List<ChatMessage>
        {
            new(ChatRole.User, userCommand ?? string.Empty)
        };
        var output = new StringBuilder();
        UsageDetails usage = null;

        while (nextMessages != null)
        {
            var approvalRequests = new List<ToolApprovalRequestContent>();
            var updates = await aiModelService.RunAgentStreamingWithUsageAsync(
                agentContext.Agent,
                nextMessages,
                session,
                cancellationToken,
                onUpdate,
                AgentModelFallbackResolver.BuildModelDtoFromSetting(agentContext.Setting, "AgentsManager.HumanApproval"),
                "AgentsManager.HumanApproval");
            foreach (var update in updates)
            {
                var updateText = ChatGroupTextHelpers.ExtractAgentResponseUpdateText(update);
                if (!string.IsNullOrWhiteSpace(updateText))
                {
                    output.Append(updateText);
                }

                if (update?.Contents?.FirstOrDefault(z => z is UsageContent) is UsageContent usageContent
                    && usageContent.Details != null)
                {
                    usage = usageContent.Details;
                }

                if (update?.Contents != null)
                {
                    approvalRequests.AddRange(update.Contents.OfType<ToolApprovalRequestContent>());
                }
            }

            if (approvalRequests.Count == 0)
            {
                break;
            }

            var pendingRequests = approvalRequests
                .Select(approval => _humanInTheLoopRequestStore.RegisterToolApproval(
                    chatTask.Id,
                    agentContext.Agent.Name,
                    approval,
                    decision => approval.CreateResponse(decision.Approved, decision.Reason),
                    correlationId,
                    recipientUserId))
                .ToList();

            foreach (var pending in pendingRequests)
            {
                await AttachToolApprovalNotificationAsync(
                    pending,
                    chatTask.Id,
                    recipientUserId).ConfigureAwait(false);
            }

            await chatTaskService.SetStatus(ChatTask_Status.Paused, chatTask);
            PublishStatusEvent(chatTask.Id, ChatTask_Status.Paused);
            foreach (var pending in pendingRequests)
            {
                PublishHumanRequestEvent(chatTask.Id, pending.ToDto(), roundIndex);
            }

            var responses = new List<ChatMessage>();
            foreach (var pending in pendingRequests)
            {
                var decision = await pending.Completion.WaitAsync(cancellationToken);
                var response = pending.ResolvedResponse;
                if (response is ToolApprovalResponseContent approvalResponse)
                {
                    responses.Add(new ChatMessage(ChatRole.User, new[] { approvalResponse }));
                }

                PublishHumanResolvedEvent(chatTask.Id, pending.RequestId, decision);
            }

            await chatTaskService.SetStatus(ChatTask_Status.Chatting, chatTask);
            PublishStatusEvent(chatTask.Id, ChatTask_Status.Chatting);
            nextMessages = responses;
        }

        return new HumanApprovalExecutionResult
        {
            Output = output.ToString(),
            Usage = usage
        };
    }

    private sealed class SingleAgentForbiddenFallbackResult
    {
        public bool Success { get; init; }
        public string Output { get; init; } = string.Empty;
        public UsageDetails Usage { get; init; }
        public string FallbackName { get; init; } = string.Empty;
        public string Error { get; init; } = string.Empty;
    }

    /// <summary>
    /// Attempts same-model direct, alternate-deployment, and system-default fallbacks
    /// after a single-agent forbidden response.
    /// </summary>
    /// <param name="agentContext">The participant runtime context.</param>
    /// <param name="userCommand">The user command.</param>
    /// <param name="aiModelService">The AI model service.</param>
    /// <param name="scene">The diagnostic scene.</param>
    /// <returns>A task containing the first successful fallback output or accumulated errors.</returns>
    private async Task<SingleAgentForbiddenFallbackResult> TryRunSingleAgentForbiddenFallbackAsync(
        AgentRuntimeContext agentContext,
        string userCommand,
        AIModelService aiModelService,
        string scene)
    {
        var currentSetting = agentContext.Setting ?? (Senparc.AI.Config.SenparcAiSetting as SenparcAiSetting);
        var currentModel = AgentModelFallbackResolver.BuildModelDtoFromSetting(currentSetting, "AgentsManager.Current");
        var fallbackErrors = new List<string>();

        if (currentSetting != null)
        {
            try
            {
                SenparcTrace.SendCustomLog(
                    "AgentsManager.AI.StreamFallback",
                    $"{scene} 开始尝试回退（同模型非流式）。Model={AgentModelFallbackResolver.BuildModelDiagnosticInfo(currentModel)}");

                var sameModelDirectResult = await RunSingleAgentWithSettingAsync(
                    agentContext,
                    currentSetting,
                    userCommand,
                    $"{agentContext.Template.Name}-direct-fallback",
                    aiModelService);

                if (!string.IsNullOrWhiteSpace(sameModelDirectResult.Output))
                {
                    SenparcTrace.SendCustomLog(
                        "AgentsManager.AI.StreamFallback",
                        $"{scene} 403 后回退成功（同模型非流式）。Model={AgentModelFallbackResolver.BuildModelDiagnosticInfo(currentModel)}");

                    return new SingleAgentForbiddenFallbackResult
                    {
                        Success = true,
                        Output = sameModelDirectResult.Output,
                        Usage = sameModelDirectResult.Usage,
                        FallbackName = "SameModelNonStream"
                    };
                }

                fallbackErrors.Add("同模型非流式回退返回空结果");
            }
            catch (Exception sameModelEx)
            {
                fallbackErrors.Add($"同模型非流式回退失败：{AgentModelFallbackResolver.FlattenExceptionMessages(sameModelEx)}");
            }
        }

        if (AgentModelFallbackResolver.TryBuildAlternateDeploymentModel(currentModel, out var deploymentModel) && deploymentModel != null)
        {
            try
            {
                SenparcTrace.SendCustomLog(
                    "AgentsManager.AI.DeploymentFallback",
                    $"{scene} 开始尝试回退（DeploymentName=ModelId）。Current={AgentModelFallbackResolver.BuildModelDiagnosticInfo(currentModel)}; Fallback={AgentModelFallbackResolver.BuildModelDiagnosticInfo(deploymentModel)}");

                var deploymentSetting = aiModelService.BuildSenparcAiSetting(deploymentModel);
                var deploymentResult = await RunSingleAgentWithSettingAsync(
                    agentContext,
                    deploymentSetting,
                    userCommand,
                    $"{agentContext.Template.Name}-deployment-fallback",
                    aiModelService);

                if (!string.IsNullOrWhiteSpace(deploymentResult.Output))
                {
                    SenparcTrace.SendCustomLog(
                        "AgentsManager.AI.DeploymentFallback",
                        $"{scene} 403 回退成功（DeploymentName=ModelId）。Current={AgentModelFallbackResolver.BuildModelDiagnosticInfo(currentModel)}; Fallback={AgentModelFallbackResolver.BuildModelDiagnosticInfo(deploymentModel)}");

                    return new SingleAgentForbiddenFallbackResult
                    {
                        Success = true,
                        Output = deploymentResult.Output,
                        Usage = deploymentResult.Usage,
                        FallbackName = "DeploymentName=ModelId"
                    };
                }

                fallbackErrors.Add("Deployment 回退返回空结果");
            }
            catch (Exception deploymentEx)
            {
                fallbackErrors.Add($"Deployment 回退失败：{AgentModelFallbackResolver.FlattenExceptionMessages(deploymentEx)}");
            }
        }

        var defaultSetting = Senparc.AI.Config.SenparcAiSetting as SenparcAiSetting;
        if (defaultSetting != null && AgentModelFallbackResolver.CanUseDefaultChatFallback(defaultSetting))
        {
            var defaultModel = AgentModelFallbackResolver.BuildModelDtoFromSetting(defaultSetting, "AgentsManager.SystemDefault");
            if (!AgentModelFallbackResolver.IsSameChatConfig(currentModel, defaultModel))
            {
                try
                {
                    SenparcTrace.SendCustomLog(
                        "AgentsManager.AI.DefaultFallback",
                        $"{scene} 开始尝试回退（SystemDefault）。Current={AgentModelFallbackResolver.BuildModelDiagnosticInfo(currentModel)}; Default={AgentModelFallbackResolver.BuildModelDiagnosticInfo(defaultModel)}");

                    var defaultResult = await RunSingleAgentWithSettingAsync(
                        agentContext,
                        defaultSetting,
                        userCommand,
                        $"{agentContext.Template.Name}-default-fallback",
                        aiModelService);

                    if (!string.IsNullOrWhiteSpace(defaultResult.Output))
                    {
                        SenparcTrace.SendCustomLog(
                            "AgentsManager.AI.DefaultFallback",
                            $"{scene} 403 回退成功（SystemDefault）。Current={AgentModelFallbackResolver.BuildModelDiagnosticInfo(currentModel)}; Default={AgentModelFallbackResolver.BuildModelDiagnosticInfo(defaultModel)}");

                        return new SingleAgentForbiddenFallbackResult
                        {
                            Success = true,
                            Output = defaultResult.Output,
                            Usage = defaultResult.Usage,
                            FallbackName = "SystemDefaultChat"
                        };
                    }

                    fallbackErrors.Add("系统默认模型回退返回空结果");
                }
                catch (Exception defaultEx)
                {
                    fallbackErrors.Add($"系统默认模型回退失败：{AgentModelFallbackResolver.FlattenExceptionMessages(defaultEx)}");
                }
            }
        }

        return new SingleAgentForbiddenFallbackResult
        {
            Success = false,
            Error = fallbackErrors.Count == 0 ? "无可用回退方案" : string.Join(" | ", fallbackErrors)
        };
    }

    /// <summary>
    /// Runs one participant with an explicitly supplied AI setting and cloned agent options.
    /// </summary>
    /// <param name="agentContext">The participant runtime context.</param>
    /// <param name="setting">The AI setting to use.</param>
    /// <param name="userCommand">The prompt to execute.</param>
    /// <param name="runnerName">The runner name.</param>
    /// <param name="aiModelService">The AI model service.</param>
    /// <returns>A task containing output and usage details.</returns>
    private static async Task<(string Output, UsageDetails Usage)> RunSingleAgentWithSettingAsync(
        AgentRuntimeContext agentContext,
        SenparcAiSetting setting,
        string userCommand,
        string runnerName,
        AIModelService aiModelService)
    {
        var handler = new AgentAiHandler(setting);
        var runner = await handler
            .IWantTo(setting)
            .ConfigChatModel(runnerName, CloneAgentOptions(agentContext.AgentOptions))
            .BuildKernelWithAgentSessionAsync();

        var runResult = await ExecuteRunnerWithSessionRetryAsync(
            runner,
            userCommand,
            null,
            aiModelService,
            AgentModelFallbackResolver.BuildModelDtoFromSetting(setting, "AgentsManager.Fallback"),
            "AgentsManager.Fallback");
        var output = runResult?.OutputString;
        if (string.IsNullOrWhiteSpace(output) && runResult?.Result != null)
        {
            output = ChatGroupTextHelpers.ExtractAgentResponseText(runResult.Result);
        }

        if (AgentModelFallbackResolver.ContainsServiceFailureSignature(output))
        {
            throw new NcfExceptionBase(output.Trim());
        }

        return (output ?? string.Empty, runResult?.Result?.Usage);
    }

    /// <summary>
    /// Runs an agent request with its session and retries without that session when session-bound execution fails.
    /// </summary>
    /// <param name="runner">The configured runner.</param>
    /// <param name="userCommand">The prompt to execute.</param>
    /// <param name="onUpdate">Optional streaming callback.</param>
    /// <param name="aiModelService">The AI model service.</param>
    /// <param name="model">The model DTO used for diagnostics.</param>
    /// <param name="source">The usage source label.</param>
    /// <returns>A task containing the AI result.</returns>
    private static async Task<SenparcKernelAiResult<string>> ExecuteRunnerWithSessionRetryAsync(
        IWantToRun runner,
        string userCommand,
        Action<AgentResponseUpdate> onUpdate,
        AIModelService aiModelService,
        AIModelDto model,
        string source)
    {
        var session = runner?.Kernel?.AgentSession;
        if (onUpdate == null)
        {
            try
            {
                return await aiModelService.RunChatWithUsageAsync(
                    runner,
                    userCommand,
                    session,
                    model: model,
                    source: source);
            }
            catch when (session != null)
            {
                return await aiModelService.RunChatWithUsageAsync(
                    runner,
                    userCommand,
                    null,
                    model: model,
                    source: source);
            }
        }

        try
        {
            return await aiModelService.RunChatWithUsageAsync(
                runner,
                userCommand,
                session,
                onUpdate,
                model,
                source);
        }
        catch when (session != null)
        {
            return await aiModelService.RunChatWithUsageAsync(
                runner,
                userCommand,
                null,
                onUpdate,
                model,
                source);
        }
    }

    /// <summary>
    /// Persists one participant message, updates usage totals, and optionally sends an external message.
    /// </summary>
    /// <param name="speakerContext">The speaking participant.</param>
    /// <param name="messageText">The message text.</param>
    /// <param name="chatGroup">The chat group entity.</param>
    /// <param name="chatGroupDto">The group DTO.</param>
    /// <param name="chatTaskDto">The task DTO.</param>
    /// <param name="chatGroupHistoryService">The history service.</param>
    /// <param name="chatTask">The task entity.</param>
    /// <param name="chatTaskService">The task service.</param>
    /// <param name="logger">The task log builder.</param>
    /// <param name="usageSnapshot">The usage snapshot to persist.</param>
    /// <returns>A task containing the created history record.</returns>
    private static async Task<ChatGroupHistory> SaveAgentMessageAsync(
        AgentRuntimeContext speakerContext,
        string messageText,
        ChatGroup chatGroup,
        ChatGroupDto chatGroupDto,
        ChatTaskDto chatTaskDto,
        ChatGroupHistoryService chatGroupHistoryService,
        ChatTask chatTask,
        ChatTaskService chatTaskService,
        StringBuilder logger,
        ChatUsageSnapshot usageSnapshot)
    {
        if (speakerContext.TemplateDto != null)
        {
            try
            {
                await AgentTemplatePrintMessageMiddleware.SendWechatMessageAsync(
                    messageText,
                    speakerContext.TemplateDto,
                    chatGroupDto,
                    chatTaskDto);
            }
            catch (Exception ex)
            {
                SenparcTrace.SendCustomLog("SendWechatMessage 发生异常", ex.Message);
            }
        }

        var usageRemark = ChatUsageRemarkCodec.EncodeMessage(usageSnapshot);

        logger.AppendLine($"[{chatGroup.Name}]组 {speakerContext.Agent.Name} 发送消息：{messageText}");

        var historyDto = new ChatGroupHistoryDto
        {
            ChatGroupId = chatGroupDto.Id,
            ChatTaskId = chatTaskDto.Id,
            FromAgentTemplateId = speakerContext.LocalAgentTemplateId,
            ToAgentTemplateId = speakerContext.LocalAgentTemplateId,
            FromParticipantKey = speakerContext.ParticipantKey,
            FromParticipantKind = speakerContext.ParticipantKind,
            FromParticipantName = speakerContext.Agent.Name,
            Message = messageText,
            MessageType = MessageType.Text,
            Status = Status.Finished,
            AdminRemark = usageRemark
        };

        var history = await chatGroupHistoryService.CreateHistory(historyDto);
        await chatTaskService.UpdateUsageAggregateAsync(chatTask, usageSnapshot);
        chatTaskDto.TotalPromptTokens += usageSnapshot?.PromptTokens ?? 0;
        chatTaskDto.TotalCompletionTokens += usageSnapshot?.CompletionTokens ?? 0;
        chatTaskDto.TotalTokens += usageSnapshot?.TotalTokens ?? 0;
        chatTaskDto.TotalRounds += 1;

        return history;
    }

    /// <summary>
    /// Converts provider usage details and response timing into the persisted usage snapshot.
    /// </summary>
    /// <param name="usage">Provider usage details.</param>
    /// <param name="responseMilliseconds">Elapsed response time.</param>
    /// <param name="roundIndex">The round index.</param>
    /// <param name="responseId">The response identifier.</param>
    /// <returns>A normalized usage snapshot.</returns>
    private static ChatUsageSnapshot BuildUsageSnapshot(
        UsageDetails usage,
        int responseMilliseconds,
        int roundIndex,
        string responseId)
    {
        var promptTokens = ChatGroupTextHelpers.ClampToInt(usage?.InputTokenCount ?? 0);
        var completionTokens = ChatGroupTextHelpers.ClampToInt(usage?.OutputTokenCount ?? 0);
        var totalTokens = ChatGroupTextHelpers.ClampToInt(usage?.TotalTokenCount ?? 0);
        if (totalTokens <= 0)
        {
            totalTokens = promptTokens + completionTokens;
        }

        return new ChatUsageSnapshot
        {
            PromptTokens = promptTokens,
            CompletionTokens = completionTokens,
            TotalTokens = totalTokens,
            ResponseMilliseconds = Math.Max(0, responseMilliseconds),
            RoundIndex = Math.Max(0, roundIndex),
            ResponseId = responseId
        };
    }

    /// <summary>
    /// Splits non-streamed output into synthetic chunks so clients receive the same
    /// stream event shape as a streamed response.
    /// </summary>
    /// <param name="chatTaskId">The task identifier.</param>
    /// <param name="fromAgentTemplateId">The local agent template identifier.</param>
    /// <param name="fromAgentName">The agent display name.</param>
    /// <param name="responseId">The response identifier.</param>
    /// <param name="text">The complete output text.</param>
    /// <param name="roundIndex">The chat round index.</param>
    /// <param name="participantKey">The participant key.</param>
    /// <param name="participantKind">The participant kind.</param>
    private async Task PublishSyntheticChunkEventsAsync(
        int chatTaskId,
        int? fromAgentTemplateId,
        string fromAgentName,
        string responseId,
        string text,
        int roundIndex,
        string participantKey = null,
        string participantKind = null)
    {
        if (string.IsNullOrWhiteSpace(responseId) || string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var chunkList = ChatGroupTextHelpers.SplitStreamText(text).ToList();
        if (chunkList.Count == 0)
        {
            return;
        }

        for (var i = 0; i < chunkList.Count; i++)
        {
            PublishChunkEvent(
                chatTaskId,
                fromAgentTemplateId,
                fromAgentName,
                responseId,
                chunkList[i],
                roundIndex,
                participantKey,
                participantKind);

            if (i < chunkList.Count - 1)
            {

                await Task.Delay(28);
            }
        }
    }

    /// <summary>
    /// Creates an independent copy of chat-client agent options.
    /// </summary>
    /// <param name="options">The options to clone.</param>
    /// <returns>A mutable options copy.</returns>
    private static ChatClientAgentOptions CloneAgentOptions(ChatClientAgentOptions options)
    {
        if (options == null)
        {
            return new ChatClientAgentOptions
            {
                ChatOptions = new ChatOptions()
            };
        }

        return new ChatClientAgentOptions
        {
            Name = options.Name,
            Description = options.Description,
            ChatOptions = CloneChatOptions(options.ChatOptions)
        };
    }

    /// <summary>
    /// Creates an independent copy of chat-generation options and tool configuration.
    /// </summary>
    /// <param name="chatOptions">The options to clone.</param>
    /// <returns>A mutable options copy.</returns>
    private static ChatOptions CloneChatOptions(ChatOptions chatOptions)
    {
        if (chatOptions == null)
        {
            return new ChatOptions();
        }

        return new ChatOptions
        {
            Instructions = chatOptions.Instructions,
            MaxOutputTokens = chatOptions.MaxOutputTokens,
            Temperature = chatOptions.Temperature,
            TopP = chatOptions.TopP,
            FrequencyPenalty = chatOptions.FrequencyPenalty,
            PresencePenalty = chatOptions.PresencePenalty,
            AllowMultipleToolCalls = chatOptions.AllowMultipleToolCalls,
            StopSequences = chatOptions.StopSequences?.ToList() ?? new List<string>(),
            Tools = chatOptions.Tools?.ToList()
        };
    }

    /// <summary>
    /// Publishes one non-final response chunk to the task stream hub.
    /// </summary>
    /// <param name="chatTaskId">The task identifier.</param>
    /// <param name="fromAgentTemplateId">The local agent template identifier.</param>
    /// <param name="fromAgentName">The agent display name.</param>
    /// <param name="responseId">The response identifier.</param>
    /// <param name="text">The chunk text.</param>
    /// <param name="roundIndex">The chat round index.</param>
    /// <param name="participantKey">The participant key.</param>
    /// <param name="participantKind">The participant kind.</param>
    private void PublishChunkEvent(
        int chatTaskId,
        int? fromAgentTemplateId,
        string fromAgentName,
        string responseId,
        string text,
        int roundIndex,
        string participantKey = null,
        string participantKind = null)
    {
        _chatTaskStreamHub.Publish(new ChatTaskStreamEvent
        {
            EventType = "chunk",
            ChatTaskId = chatTaskId,
            FromAgentTemplateId = fromAgentTemplateId,
            FromParticipantKey = participantKey,
            FromParticipantKind = participantKind,
            FromAgentName = fromAgentName,
            ResponseId = responseId,
            Text = text,
            IsFinal = false,
            RoundIndex = roundIndex,
            Timestamp = DateTimeOffset.Now
        });
    }

    /// <summary>
    /// Publishes a final message event with persisted history and usage metadata.
    /// </summary>
    /// <param name="chatTaskId">The task identifier.</param>
    /// <param name="historyId">The persisted history identifier.</param>
    /// <param name="fromAgentTemplateId">The local agent template identifier.</param>
    /// <param name="fromAgentName">The agent display name.</param>
    /// <param name="responseId">The response identifier.</param>
    /// <param name="message">The complete message.</param>
    /// <param name="usageSnapshot">The usage metadata.</param>
    /// <param name="participantKey">The participant key.</param>
    /// <param name="participantKind">The participant kind.</param>
    private void PublishMessageEvent(
        int chatTaskId,
        int? historyId,
        int? fromAgentTemplateId,
        string fromAgentName,
        string responseId,
        string message,
        ChatUsageSnapshot usageSnapshot,
        string participantKey = null,
        string participantKind = null)
    {
        _chatTaskStreamHub.Publish(new ChatTaskStreamEvent
        {
            EventType = "message",
            ChatTaskId = chatTaskId,
            HistoryId = historyId,
            FromAgentTemplateId = fromAgentTemplateId,
            FromParticipantKey = participantKey,
            FromParticipantKind = participantKind,
            FromAgentName = fromAgentName,
            ResponseId = responseId,
            Text = message,
            IsFinal = true,
            PromptTokens = usageSnapshot?.PromptTokens ?? 0,
            CompletionTokens = usageSnapshot?.CompletionTokens ?? 0,
            TotalTokens = usageSnapshot?.TotalTokens ?? 0,
            ResponseMilliseconds = usageSnapshot?.ResponseMilliseconds ?? 0,
            RoundIndex = usageSnapshot?.RoundIndex ?? 0,
            Timestamp = DateTimeOffset.Now
        });
    }

    /// <summary>
    /// Publishes a task status event and marks terminal statuses as final.
    /// </summary>
    /// <param name="chatTaskId">The task identifier.</param>
    /// <param name="status">The new task status.</param>
    private void PublishStatusEvent(int chatTaskId, ChatTask_Status status)
    {
        _chatTaskStreamHub.Publish(new ChatTaskStreamEvent
        {
            EventType = "status",
            ChatTaskId = chatTaskId,
            Text = status.ToString(),
            IsFinal = status == ChatTask_Status.Finished
                      || status == ChatTask_Status.Cancelled
                      || status == ChatTask_Status.Failed,
            Timestamp = DateTimeOffset.Now
        });
    }

    /// <summary>
    /// Publishes notifications and pauses the task when a human-interaction request is created.
    /// </summary>
    /// <param name="pending">The pending human request.</param>
    /// <param name="chatTask">The task entity.</param>
    /// <param name="chatTaskService">The task service.</param>
    /// <param name="recipientUserId">The notification recipient.</param>
    /// <param name="roundIndex">The chat round index.</param>
    /// <param name="tenantSnapshot">The tenant context to restore for persistence.</param>
    private async Task HandleHumanRequestCreatedAsync(
        PendingHumanRequest pending,
        ChatTask chatTask,
        ChatTaskService chatTaskService,
        string recipientUserId,
        int roundIndex,
        RequestTenantSnapshot tenantSnapshot)
    {
        if (pending == null)
        {
            return;
        }

        SenparcTrace.SendCustomLog(
            "AgentsManager.HIL.HumanTurn.Requested",
            $"Task={chatTask.Id}; Request={pending.RequestId}; Participant={pending.ParticipantKey}; " +
            $"Round={roundIndex}");
        var neuBellItemId = _agentsManagerNeuBellProvider.Send(
            chatTask.Id,
            recipientUserId,
            pending.AgentName);
        pending.SetNeuBellItemId(neuBellItemId);

        await NotifyNeuBellChangedAsync().ConfigureAwait(false);
        await SetChatTaskStatusInIsolatedScopeAsync(
            chatTask,
            ChatTask_Status.Paused,
            tenantSnapshot).ConfigureAwait(false);
        PublishStatusEvent(chatTask.Id, ChatTask_Status.Paused);
        PublishHumanRequestEvent(chatTask.Id, pending.ToDto(), roundIndex);
    }

    /// <summary>
    /// Attaches a NeuBell notification to a pending tool-approval request when one is not already attached.
    /// </summary>
    /// <param name="pending">The pending approval request.</param>
    /// <param name="chatTaskId">The task identifier.</param>
    /// <param name="recipientUserId">The notification recipient.</param>
    private async Task AttachToolApprovalNotificationAsync(
        PendingHumanRequest pending,
        int chatTaskId,
        string recipientUserId)
    {
        if (pending == null || !string.IsNullOrWhiteSpace(pending.NeuBellItemId))
        {
            return;
        }

        var itemId = _agentsManagerNeuBellProvider.SendToolApproval(
            chatTaskId,
            recipientUserId,
            pending.AgentName,
            pending.ToolName);
        pending.SetNeuBellItemId(itemId);
        await NotifyNeuBellChangedAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Publishes a human decision and resumes the task status after the request is resolved.
    /// </summary>
    /// <param name="pending">The resolved request.</param>
    /// <param name="decision">The human decision.</param>
    /// <param name="chatTask">The task entity.</param>
    /// <param name="chatTaskService">The task service.</param>
    /// <param name="tenantSnapshot">The tenant context to restore for persistence.</param>
    private async Task HandleHumanRequestResolvedAsync(
        PendingHumanRequest pending,
        HumanInTheLoopDecision decision,
        ChatTask chatTask,
        ChatTaskService chatTaskService,
        RequestTenantSnapshot tenantSnapshot)
    {
        if (pending == null || decision == null)
        {
            return;
        }

        SenparcTrace.SendCustomLog(
            "AgentsManager.HIL.HumanTurn.Resolved",
            $"Task={chatTask.Id}; Request={pending.RequestId}; Participant={pending.ParticipantKey}; " +
            $"Approved={decision.Approved}; InputLength={decision.Input?.Trim().Length ?? 0}");
        PublishHumanResolvedEvent(chatTask.Id, pending.RequestId, decision);
        await SetChatTaskStatusInIsolatedScopeAsync(
            chatTask,
            ChatTask_Status.Chatting,
            tenantSnapshot).ConfigureAwait(false);
        PublishStatusEvent(chatTask.Id, ChatTask_Status.Chatting);
    }

    /// <summary>
    /// Persists a task status through a fresh dependency-injection scope and restored tenant context.
    /// </summary>
    /// <param name="chatTask">The in-memory task entity.</param>
    /// <param name="status">The status to persist.</param>
    /// <param name="tenantSnapshot">The tenant context to restore.</param>
    /// <exception cref="InvalidOperationException">Thrown when the persisted task no longer exists.</exception>
    private async Task SetChatTaskStatusInIsolatedScopeAsync(
        ChatTask chatTask,
        ChatTask_Status status,
        RequestTenantSnapshot tenantSnapshot = null)
    {
        ArgumentNullException.ThrowIfNull(chatTask);
        chatTask.ChangeStatus(status);

        using var scope = _scopeFactory.CreateScope();
        tenantSnapshot.Restore(scope.ServiceProvider);
        var isolatedTaskService = scope.ServiceProvider.GetRequiredService<ChatTaskService>();
        var persistedTask = await isolatedTaskService
            .GetObjectAsync(item => item.Id == chatTask.Id)
            .ConfigureAwait(false);
        if (persistedTask == null)
        {
            throw new InvalidOperationException($"ChatTask 不存在：{chatTask.Id}");
        }

        await isolatedTaskService.SetStatus(status, persistedTask).ConfigureAwait(false);
    }

    /// <summary>
    /// Notifies the NeuBell publisher that AgentsManager notifications changed.
    /// </summary>
    private async Task NotifyNeuBellChangedAsync()
    {
        var publisher = SenparcDI.GetServiceProvider(true).GetService<INeuBellPublisher>();
        if (publisher != null)
        {
            await publisher.NotifyChangedAsync(AgentsManagerNeuBellProvider.ProviderIdValue).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Publishes a synthetic task-stream event describing a newly created human-approval request.
    /// </summary>
    /// <param name="chatTaskId">The chat task receiving the approval request.</param>
    /// <param name="request">The approval request details to publish.</param>
    /// <param name="roundIndex">The chat round in which the request was created.</param>
    public void PublishHumanRequestEvent(int chatTaskId, HumanInTheLoopRequestDto request, int roundIndex)
    {
        if (request == null)
        {
            return;
        }

        _chatTaskStreamHub.Publish(new ChatTaskStreamEvent
        {
            EventType = "humanRequest",
            ChatTaskId = chatTaskId,
            HumanRequestId = request.RequestId,
            HumanRequestType = request.RequestType,
            HumanToolName = request.ToolName,
            HumanToolArguments = request.ToolArguments,
            HumanParticipantKey = request.ParticipantKey,
            HumanNeuBellItemId = request.NeuBellItemId,
            Text = request.Prompt,
            IsFinal = false,
            FromAgentName = request.AgentName,
            RoundIndex = roundIndex,
            Timestamp = DateTimeOffset.Now
        });
    }

    /// <summary>
    /// Publishes a synthetic task-stream event describing the resolution of a human-approval request.
    /// </summary>
    /// <param name="chatTaskId">The chat task receiving the resolution event.</param>
    /// <param name="requestId">The approval request identifier.</param>
    /// <param name="decision">The decision recorded by the human participant.</param>
    public void PublishHumanResolvedEvent(int chatTaskId, string requestId, HumanInTheLoopDecision decision)
    {
        if (string.IsNullOrWhiteSpace(requestId) || decision == null)
        {
            return;
        }

        _chatTaskStreamHub.Publish(new ChatTaskStreamEvent
        {
            EventType = "humanResolved",
            ChatTaskId = chatTaskId,
            HumanRequestId = requestId,
            HumanApproved = decision.Approved,
            HumanReason = decision.Reason,
            Text = decision.Approved ? "人工批准" : "人工拒绝",
            IsFinal = true,
            Timestamp = DateTimeOffset.Now
        });
    }

}
