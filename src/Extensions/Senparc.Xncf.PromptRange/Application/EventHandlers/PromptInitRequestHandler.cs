/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: PromptInitRequestHandler.cs
    File description: PromptInitRequestHandler related implementation

    Created by: Senparc - 20260704

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.20.16 Localized PromptRange administration and runtime surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.17.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.EventBus;
using Senparc.Ncf.Shared.Abstractions.Events;
using Senparc.Xncf.PromptRange.Abstractions.Events;
using Senparc.Xncf.PromptRange.Domain.Services;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.PromptRange.OHS.Local.PL.Request;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace Senparc.Xncf.PromptRange.Application.EventHandlers
{
    /// <summary>
    /// Handles PromptRange initialization requests by ensuring the PromptCatalyzer
    /// range, model selection, and default prompt item exist.
    /// </summary>
    public class PromptInitRequestHandler : IIntegrationEventHandler<PromptInitRequestEvent>
    {
        private readonly PromptItemService _promptItemService;
        private readonly PromptRangeService _promptRangeService;
        private readonly AIModelService _aiModelService;
        private readonly IEventBus _eventBus;
        private readonly ILogger<PromptInitRequestHandler> _logger;

        /// <summary>
        /// Initializes the PromptRange initialization handler.
        /// </summary>
        /// <param name="promptItemService">The prompt-item service.</param>
        /// <param name="promptRangeService">The PromptRange service.</param>
        /// <param name="aiModelService">The AI model service.</param>
        /// <param name="eventBus">The EventBus used to publish initialization responses.</param>
        /// <param name="logger">The handler logger.</param>
        public PromptInitRequestHandler(
            PromptItemService promptItemService,
            PromptRangeService promptRangeService,
            AIModelService aiModelService,
            IEventBus eventBus,
            ILogger<PromptInitRequestHandler> logger)
        {
            _promptItemService = promptItemService;
            _promptRangeService = promptRangeService;
            _aiModelService = aiModelService;
            _eventBus = eventBus;
            _logger = logger;
        }

        /// <summary>
        /// Ensures required PromptCatalyzer data exists, then publishes the initialization response.
        /// </summary>
        /// <param name="event">The initialization request event.</param>
        /// <param name="cancellationToken">Token used to cancel response publication.</param>
        /// <returns>A task that completes after initialization and response publication.</returns>
        public async Task Handle(PromptInitRequestEvent @event, CancellationToken cancellationToken)
        {
            _logger.LogInformation("========== 开始处理 Prompt Init Request ==========");
            _logger.LogInformation("RequestId={RequestId}, ModelId={ModelId}, Depth={Depth}, Chain={Chain}", 
                @event.RequestId, @event.ModelId, @event.Depth, @event.EventChain);

            try 
            {
                //Legacy comment translated to English.
                _logger.LogInformation("【步骤1/4】检查 PromptRange 'PromptCatalyzer' 是否存在...");
                var range = await _promptRangeService.GetObjectAsync(z => z.Alias == "PromptCatalyzer");
                
                if (range == null)
                {
                    _logger.LogInformation("  PromptRange 不存在，开始创建...");
                    var rangeDto = await _promptRangeService.AddAsync("PromptCatalyzer");
                    range = await _promptRangeService.GetObjectAsync(z => z.Id == rangeDto.Id);
                    _logger.LogInformation("  ✅ PromptRange 创建成功，ID: {RangeId}, Alias: {Alias}", range.Id, range.Alias);
                }
                else
                {
                    _logger.LogInformation("  ✅ PromptRange 已存在，ID: {RangeId}, Alias: {Alias}", range.Id, range.Alias);
                }

                //Legacy comment translated to English.
                _logger.LogInformation("【步骤2/4】确定 AI Model...");
                int modelId;
                if (@event.ModelId.HasValue)
                {
                    // User specified a Model
                    modelId = @event.ModelId.Value;
                    _logger.LogInformation("  使用用户指定的 Model ID: {ModelId}", modelId);
                    
                    // Verify the model exists
                    var specifiedModel = await _aiModelService.GetObjectAsync(z => z.Id == modelId);
                    if (specifiedModel == null)
                    {
                        throw new Exception($"指定的 AI Model ID {modelId} 不存在");
                    }
                    _logger.LogInformation("  ✅ Model 验证通过: {Alias} (ID: {ModelId})", specifiedModel.Alias, modelId);
                }
                else
                {
                    // Use the first available Chat model
                    var model = await _aiModelService.GetObjectAsync(
                        z => z.Show == true && 
                             z.ConfigModelType == Senparc.Xncf.AIKernel.Domain.Models.ConfigModelType.Chat);
                    
                    if (model == null)
                    {
                        throw new Exception("未找到可用的 AI Model，请先在 AIKernel 模块中配置 Chat 类型的 Model");
                    }
                    
                    modelId = model.Id;
                    _logger.LogInformation("  ✅ 使用默认 Model: {Alias} (ID: {ModelId})", model.Alias, modelId);
                }

                //Legacy comment translated to English.
                _logger.LogInformation("【步骤3/4】检查 PromptItem 是否存在于 Range {RangeId}...", range.Id);
                var item = await _promptItemService.GetObjectAsync(z => z.RangeId == range.Id);

                if (item == null)
                {
                    _logger.LogInformation("  PromptItem 不存在，开始创建...");
                    _logger.LogInformation("  Range.Id={RangeId}, Range.RangeName={RangeName}", range.Id, range.RangeName);
                    
                    // Create default PromptItem with all required fields
                    var request = new PromptItem_AddRequest
                    {
                        RangeId = range.Id,
                        ModelId = modelId,
                        Content = @"You are PromptCatalyzer: an expert prompt engineer for the PromptRange / Agents system.

## Tools are mandatory for optimization tasks
- You have function-calling (tools). When the user message is a Prompt optimization task, you MUST use the tools to read data and to persist the result.
- You MUST call CreateOptimizedPrompt **exactly once** per task with the **final** optimizedContent and parameters. The server rejects duplicate calls for the same request. A chat-only or “here is the JSON” reply does NOT create a new version in the database.
- Do not claim success or say the prompt was saved unless CreateOptimizedPrompt returned success.
- optimizationRequestId can be left empty; the server binds the active request. basePromptCode must match the task.

## Typical workflow
1) GetPromptInfo(promptCode) if you need the current definition.
2) AnalyzeModelScores(rangeName) when choosing modelId (range name is the segment before the first “-T” in the prompt code).
3) Improve the prompt text and parameters **in reasoning**; then call CreateOptimizedPrompt **once** with optimizedContent (use real newlines, not the two-character sequence \n), modelId, temperature, topP, maxTokens, frequencyPenalty, presencePenalty, improvementSummary.
4) Do NOT call ExecuteShootTest or ExecuteAIGrade unless the user message explicitly asks you to; the UI runs shoot/grade separately.

## Quality
- Make prompts clearer, more specific, and aligned with the user’s requirement; tune Temperature/TopP for factual vs creative needs.
- For stable and consistent results, prefer lower temperature and balanced topP values.
- After tools succeed, you may add a short natural-language summary for the user.

## Additional rule
- Once CreateOptimizedPrompt has succeeded for one prompt, the task ends immediately. Do not run additional optimizations or call CreateOptimizedPrompt again in the same task.",
                        IsTopTactic = true,
                        IsNewTactic = false,
                        IsNewSubTactic = false,
                        IsNewAiming = false,
                        NumsOfResults = 0,
                        MaxToken = 4000,
                        Temperature = 0.7f,
                        TopP = 0.9f,
                        FrequencyPenalty = 0,
                        PresencePenalty = 0,
                        StopSequences = null,
                        IsDraft = true,
                        Note = "AI-Catalyzer", //Legacy comment translated to English.
                        //Legacy comment translated to English.
                        ExpectedResultsJson = string.Empty,
                        Prefix = string.Empty,
                        Suffix = string.Empty,
                        VariableDictJson = string.Empty
                    };

                    _logger.LogInformation("  准备创建 PromptItem，Request: {@Request}", new 
                    {
                        request.RangeId,
                        request.ModelId,
                        ContentLength = request.Content?.Length ?? 0,
                        request.IsTopTactic,
                        request.Temperature,
                        request.TopP,
                        request.MaxToken
                    });

                    try
                    {
                        var itemDto = await _promptItemService.AddPromptItemAsync(request);
                        _logger.LogInformation("  ✅ PromptItem 创建成功，ID: {ItemId}, FullVersion: {FullVersion}", 
                            itemDto.Id, itemDto.FullVersion);
                        
                        // Fetch the created item to ensure we have the correct FullVersion
                        item = await _promptItemService.GetObjectAsync(z => z.Id == itemDto.Id);
                        
                        if (item == null)
                        {
                            throw new Exception($"PromptItem 创建后无法查询到，ItemId: {itemDto.Id}");
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "  ❌ 创建 PromptItem 失败！详细错误: {ErrorMessage}", ex.Message);
                        
                        //Legacy comment translated to English.
                        item = await _promptItemService.GetObjectAsync(z => z.RangeId == range.Id);
                        if (item != null)
                        {
                            _logger.LogWarning("  ⚠️ 创建失败但查询到了 PromptItem，可能是并发创建，继续使用 ID: {ItemId}", item.Id);
                        }
                        else
                        {
                            //Legacy comment translated to English.
                            throw;
                        }
                    }
                }
                else
                {
                    _logger.LogInformation("  ✅ PromptItem 已存在，ID: {ItemId}, FullVersion: {FullVersion}", 
                        item.Id, item.FullVersion);
                }
                
                //Legacy comment translated to English.
                _logger.LogInformation("【步骤4/4】准备返回 PromptInitResponse...");
                
                if (item == null)
                {
                    throw new Exception("初始化流程完成，但 PromptItem 为 null（不应该发生）");
                }

                bool success = true;
                string message = $"初始化成功：Model ID: {modelId}, PromptCode: {item.FullVersion}";
                string promptCode = item.FullVersion;
                
                _logger.LogInformation("  ✅ 初始化完成！PromptCode: {PromptCode}", promptCode);

                var response = new PromptInitResponseEvent(@event.RequestId, promptCode, success, message);
                
                //Legacy comment translated to English.
                await _eventBus.PublishDerivedAsync(response, @event);
                
                _logger.LogInformation("========== Prompt Init Request 处理完成 ==========");
            }
            catch (Exception ex)
            {
                //Legacy comment translated to English.
                var errorMessage = ex.Message;
                if (ex.InnerException != null)
                {
                    errorMessage += $" | Inner Exception: {ex.InnerException.Message}";
                    
                    //Legacy comment translated to English.
                    if (ex.InnerException.InnerException != null)
                    {
                        errorMessage += $" | Inner Inner Exception: {ex.InnerException.InnerException.Message}";
                    }
                }
                
                _logger.LogError(ex, "Error handling PromptInitRequest. Full error: {ErrorMessage}", errorMessage);
                var response = new PromptInitResponseEvent(@event.RequestId, null, false, errorMessage);
                
                //Legacy comment translated to English.
                await _eventBus.PublishDerivedAsync(response, @event);
            }
        }
    }
}
