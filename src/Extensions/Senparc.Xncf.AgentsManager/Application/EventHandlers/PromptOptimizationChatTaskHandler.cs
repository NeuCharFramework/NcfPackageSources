/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: PromptOptimizationChatTaskHandler.cs
    File description: PromptOptimizationChatTaskHandler related implementation

    Created by: Senparc - 20260325

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261103
    Change description: v0.19.1 update AgentsManager with new features and improvements

    Modified by: Senparc - 20261119
    Change description: v0.19.4 Localized agent management and task surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.0.0 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Add admin chat-tool task orchestration and MCP-aware chat improvements.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.EventBus;
using Senparc.Ncf.Shared.Abstractions.Events;
using Senparc.Xncf.PromptRange.Abstractions.Events;
using Senparc.Xncf.AgentsManager.Domain.Services;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models;
using Senparc.Xncf.AgentsManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.AgentsManager.Application.Dtos;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Senparc.Xncf.AgentsManager.Application.EventHandlers
{
    /// <summary>
    /// Handles prompt-optimization request events by running the configured PromptCatalyzer
    /// ChatGroup and publishing either the generated optimization result or a fallback failure result.
    /// </summary>
    public class PromptOptimizationChatTaskHandler : IIntegrationEventHandler<PromptOptimizationRequestEvent>
    {
        private readonly ChatGroupService _chatGroupService;
        private readonly AgentsTemplateService _agentsTemplateService;
        private readonly PromptOptimizationAgentBridge _bridge;
        private readonly PromptOptimizationKernelFallbackService _kernelFallback;
        private readonly IEventBus _eventBus;
        private readonly ILogger<PromptOptimizationChatTaskHandler> _logger;

        /// <summary>
        /// Initializes the event handler with the ChatGroup, Agent, fallback, event-bus, and logging services.
        /// </summary>
        /// <param name="chatGroupService">The service used to run the optimization ChatGroup.</param>
        /// <param name="agentsTemplateService">The service used to find the PromptCatalyzer agent.</param>
        /// <param name="bridge">The bridge carrying tool-produced optimization results.</param>
        /// <param name="kernelFallback">The fallback service used when the Agent path yields no result.</param>
        /// <param name="eventBus">The integration event bus used to publish responses.</param>
        /// <param name="logger">The handler logger.</param>
        public PromptOptimizationChatTaskHandler(
            ChatGroupService chatGroupService,
            AgentsTemplateService agentsTemplateService,
            PromptOptimizationAgentBridge bridge,
            PromptOptimizationKernelFallbackService kernelFallback,
            IEventBus eventBus,
            ILogger<PromptOptimizationChatTaskHandler> logger)
        {
            _chatGroupService = chatGroupService;
            _agentsTemplateService = agentsTemplateService;
            _bridge = bridge;
            _kernelFallback = kernelFallback;
            _eventBus = eventBus;
            _logger = logger;
        }

        /// <summary>
        /// Processes one prompt-optimization request, publishes the first successful result,
        /// and cleans request-scoped bridge state even when execution fails.
        /// </summary>
        /// <param name="event">The prompt-optimization request event.</param>
        /// <param name="cancellationToken">The token passed to fallback execution.</param>
        /// <returns>A task that completes after the response event has been published or failure handled.</returns>
        public async Task Handle(PromptOptimizationRequestEvent @event, CancellationToken cancellationToken)
        {
            _logger.LogInformation("========== PromptOptimizationChatTaskHandler（Agent 主路径）==========");
            _logger.LogInformation("  RequestId: {RequestId}", @event.RequestId);

            _bridge.BeginRequest(@event.RequestId, @event.AdminUserId);

            async Task PublishFailureAsync(string error)
            {
                _bridge.CleanupRequest(@event.RequestId);
                var err = new PromptOptimizationResponseEvent(
                    @event.RequestId,
                    null,
                    null,
                    null,
                    0,
                    error,
                    false,
                    error);
                await _eventBus.PublishDerivedAsync(err, @event);
            }

            try
            {
                var chatGroup = await _chatGroupService.GetObjectAsync(z => z.Name == "PromptCatalyzer-OptimizationGroup");
                if (chatGroup == null)
                {
                    await PublishFailureAsync("PromptCatalyzer ChatGroup 未找到，请先完成初始化。");
                    return;
                }

                var agent = await _agentsTemplateService.GetObjectAsync(z => z.Name == "PromptCatalyzer");
                if (agent == null)
                {
                    await PublishFailureAsync("PromptCatalyzer Agent 未找到，请先完成初始化。");
                    return;
                }

                var aiModelId = @event.Context.ModelId;
                var agentCommand = BuildAgentCommand(@event);

                _logger.LogInformation("  即将同步运行 ChatGroup 直至对话结束，ChatGroupId={GroupId}", chatGroup.Id);

                var runGroupRequest = new ChatGroupRunCommand
                {
                    ChatGroupId = chatGroup.Id,
                    AiModelId = aiModelId,
                    AdminUserId = @event.AdminUserId,
                    PromptCommand = agentCommand,
                    Name = $"Prompt优化-{@event.RequestId}",
                    Description = $"优化 Prompt: {@event.PromptCode}",
                    Personality = false,
                    HookPlatform = HookPlatform.None,
                    HookParameter = null,
                    CorrelationId = @event.RequestId
                };

                try
                {
                    await _chatGroupService.RunChatGroupAwaitAsync(runGroupRequest);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "ChatGroup 运行异常");
                    await PublishFailureAsync($"Agent 对话失败: {ex.Message}");
                    return;
                }

                if (_bridge.TryTakeResult(@event.RequestId, out var successResponse))
                {
                    await _eventBus.PublishDerivedAsync(successResponse, @event);
                    _logger.LogInformation("  ✅ 已发布优化成功响应，NewPromptCode={Code}", successResponse.NewPromptCode);
                }
                else
                {

                    _logger.LogWarning("  Agent 未通过工具创建版本，尝试 Kernel 回退…");
                    var fallbackResponse = await _kernelFallback.TryKernelFallbackAsync(@event, cancellationToken);
                    if (fallbackResponse.Success)
                    {
                        await _eventBus.PublishDerivedAsync(fallbackResponse, @event);
                        _logger.LogInformation("  ✅ Kernel 回退成功，NewPromptCode={Code}", fallbackResponse.NewPromptCode);
                    }
                    else
                    {
                        var detail = fallbackResponse.ErrorMessage ?? fallbackResponse.EvaluationReason;
                        await PublishFailureAsync(
                            string.IsNullOrWhiteSpace(detail)
                                ? "Agent 对话已结束，但未创建新版本；Kernel 回退也失败。请在 Agents 模块查看该 ChatTask 的对话与工具记录；服务器日志关键字：PromptOptimizationChatTaskHandler、CreateOptimizedPrompt、PromptOptimizationKernelFallbackService。"
                                : $"{detail}（若工具未调用，可对照 ChatTask 记录与上述日志关键字排查。）");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PromptOptimizationChatTaskHandler 未处理异常");
                await PublishFailureAsync(ex.Message);
            }
            finally
            {
                _bridge.CleanupRequest(@event.RequestId);
            }
        }

        /// <summary>
        /// Builds the constrained natural-language command supplied to the PromptCatalyzer ChatGroup.
        /// The command defines the required inspection, optimization, and single-tool-call workflow.
        /// </summary>
        /// <param name="event">The request whose prompt, parameters, and correlation identifier are embedded.</param>
        /// <returns>The complete Agent command text.</returns>
        private string BuildAgentCommand(PromptOptimizationRequestEvent @event)
        {
            var rangeName = @event.PromptCode?.Split('-')[0]?.Trim() ?? "";

            return $@"# Prompt 优化任务（仅通过工具完成，勿编造结果）

## 关联 REQUEST_ID（服务端已自动绑定；调用 CreateOptimizedPrompt 时第一个参数可留空）
{@event.RequestId}

## 当前基准 Prompt Code
{@event.PromptCode}

## 用户需求
{@event.UserRequirement}

## 基准 Prompt 全文（须在此基础上改进）
{@event.PromptContent}

## 参考参数（可调整）
- ModelId: {@event.Context.ModelId}
- Temperature: {@event.Context.CurrentTemperature}
- TopP: {@event.Context.CurrentTopP}
- MaxTokens: {@event.Context.CurrentMaxTokens}
- FrequencyPenalty: {@event.Context.CurrentFrequencyPenalty}
- PresencePenalty: {@event.Context.CurrentPresencePenalty}

## 执行步骤
1. 使用 GetPromptInfo 读取「{@event.PromptCode}」确认现状。
2. 使用 AnalyzeModelScores 分析 Range「{rangeName}」内模型历史评分，选择合适 ModelId（无历史时可沿用 {@event.Context.ModelId}）。
3. 根据用户需求改写 Prompt 正文与参数，准备最终 optimizedContent（多行文本须为真实换行，不要写字面量 \\n）。
4. **必须且仅能**调用 CreateOptimizedPrompt **一次**（服务端会拒绝同一次任务内的重复调用，避免生成多条版本）。先完成分析与改写，再一次性传入最终 optimizedContent 与参数。第一个参数 optimizationRequestId 可留空；务必传对 basePromptCode=""{@event.PromptCode}""。其余：optimizedContent、modelId、temperature、topP、maxTokens、frequencyPenalty、presencePenalty、improvementSummary。
5. **不要**调用 ExecuteShootTest / ExecuteAIGrade：打靶与 AI 评分将由 PromptRange 页面在用户可见流程中自动执行。
6. 一旦 CreateOptimizedPrompt 成功返回，**本任务即结束**，勿再次优化或再次调用该工具。

完成后用自然语言简要总结改动要点。";
        }
    }

    /// <summary>
    /// Completes the ChatTask associated with a prompt-optimization response event.
    /// </summary>
    public class PromptOptimizationTaskCompletionHandler : IIntegrationEventHandler<PromptOptimizationResponseEvent>
    {
        private readonly ChatTaskService _chatTaskService;
        private readonly ILogger<PromptOptimizationTaskCompletionHandler> _logger;

        /// <summary>
        /// Initializes the completion handler with task persistence and logging services.
        /// </summary>
        /// <param name="chatTaskService">The service used to update the related ChatTask.</param>
        /// <param name="logger">The completion-handler logger.</param>
        public PromptOptimizationTaskCompletionHandler(
            ChatTaskService chatTaskService,
            ILogger<PromptOptimizationTaskCompletionHandler> logger)
        {
            _chatTaskService = chatTaskService;
            _logger = logger;
        }

        /// <summary>
        /// Finds the latest active ChatTask associated with the response request and marks it
        /// finished or cancelled according to the response outcome.
        /// </summary>
        /// <param name="event">The prompt-optimization response event.</param>
        /// <param name="cancellationToken">The integration-handler cancellation token.</param>
        /// <returns>A task that completes after the task status update attempt.</returns>
        public async Task Handle(PromptOptimizationResponseEvent @event, CancellationToken cancellationToken)
        {
            _logger.LogInformation("========== PromptOptimizationTaskCompletionHandler ==========");
            _logger.LogInformation("  RequestId: {RequestId}, Success: {Success}", @event.RequestId, @event.Success);

            try
            {
                var allTasks = await _chatTaskService.GetFullListAsync(
                    z => z.Status == ChatTask_Status.Chatting && z.Name != null && z.Name.Contains(@event.RequestId),
                    z => z.AddTime,
                    Ncf.Core.Enums.OrderingType.Descending);

                if (allTasks != null && allTasks.Count > 0)
                {
                    var latestTask = allTasks[0];
                    var newStatus = @event.Success ? ChatTask_Status.Finished : ChatTask_Status.Cancelled;
                    await _chatTaskService.SetStatus(newStatus, latestTask);
                    _logger.LogInformation("  ✅ ChatTask {TaskId} → {Status}", latestTask.Id, newStatus);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "更新 ChatTask 状态失败");
            }
        }
    }
}
