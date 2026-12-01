/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: PromptOptimizationPlugin.cs
    File description: PromptOptimizationPlugin related implementation

    Created by: Senparc - 20260325

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.19.4 Localized agent management and task surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.0.0 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Add admin chat-tool task orchestration and MCP-aware chat improvements.

----------------------------------------------------------------*/

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Senparc.CO2NET;
using Senparc.Xncf.PromptRange.Abstractions.Events;
using Senparc.Xncf.PromptRange.Domain.Services;
using Senparc.Xncf.PromptRange.OHS.Local.PL.Request;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.AgentsManager.Domain.Services.AIPlugins
{
    /// <summary>
    /// Exposes PromptRange analysis, optimization, shoot-test, and grading
    /// functions to the Agent tool-calling layer.
    /// </summary>
    public class PromptOptimizationPlugin
    {
        private readonly PromptOptimizationAgentBridge _bridge;
        private readonly ILogger<PromptOptimizationPlugin> _logger;
        private readonly PromptItemService _promptItemService;
        private readonly PromptRangeService _promptRangeService;
        private readonly PromptResultService _promptResultService;
        private readonly PromptProposalService _promptProposalService;

        /// <summary>Initializes the prompt-optimization plugin.</summary>
        /// <param name="bridge">The request-correlation and result bridge.</param>
        /// <param name="logger">The plugin logger.</param>
        public PromptOptimizationPlugin(PromptOptimizationAgentBridge bridge, ILogger<PromptOptimizationPlugin> logger)
        {
            _bridge = bridge;
            _logger = logger;
            var serviceProvider = SenparcDI.GetServiceProvider();
            _promptItemService = serviceProvider.GetRequiredService<PromptItemService>();
            _promptRangeService = serviceProvider.GetRequiredService<PromptRangeService>();
            _promptResultService = serviceProvider.GetRequiredService<PromptResultService>();
            _promptProposalService = serviceProvider.GetRequiredService<PromptProposalService>();
        }

        /// <summary>
        /// Converts escaped JSON string sequences into their literal text form.
        /// </summary>
        /// <param name="value">The escaped string value.</param>
        /// <returns>The unescaped text, or the original null/empty value.</returns>
        private static string UnescapeJsonString(string value)
        {
            if (string.IsNullOrEmpty(value))
                return value;
            return value
                .Replace("\\\\", "\u0001")
                .Replace("\\n", "\n")
                .Replace("\\r", "\r")
                .Replace("\\t", "\t")
                .Replace("\\\"", "\"")
                .Replace("\u0001", "\\");
        }

        /// <summary>
        /// Gets detailed information about a PromptRange prompt version.
        /// </summary>
        /// <param name="promptCode">The full prompt version code.</param>
        /// <returns>A formatted prompt-information report or an error message.</returns>
        [KernelFunction, Description("Get detailed information about a specific prompt")]
        public async Task<string> GetPromptInfo(
            [Description("The prompt code (e.g., 2025.12.28.3-T3.1-A2)")] string promptCode
        )
        {
            try
            {
                var promptResult = await _promptItemService.GetWithVersionAsync(promptCode, isAvg: true);
                if (promptResult == null || promptResult.PromptItem == null)
                {
                    return $"Error: Prompt with code '{promptCode}' not found.";
                }

                var item = promptResult.PromptItem;
                return $@"Prompt Information:
- Code: {item.FullVersion}
- Content: {item.Content}
- Model ID: {item.ModelId}
- Temperature: {item.Temperature}
- TopP: {item.TopP}
- MaxTokens: {item.MaxToken}
- FrequencyPenalty: {item.FrequencyPenalty}
- PresencePenalty: {item.PresencePenalty}
- Average Score: {item.EvalAvgScore}
- Max Score: {item.EvalMaxScore}
- Range Name: {item.RangeName}
- Note: {item.Note}";
            }
            catch (Exception ex)
            {
                return $"Error getting prompt info: {ex.Message}";
            }
        }

        /// <summary>
        /// Analyzes historical evaluation scores grouped by model.
        /// </summary>
        /// <param name="rangeName">The PromptRange name to analyze.</param>
        /// <returns>A formatted model-performance analysis.</returns>
        [KernelFunction, Description("Analyze historical scores of all models in the current range")]
        public async Task<string> AnalyzeModelScores(
            [Description("The range name (e.g., 2025.12.28.3)")] string rangeName
        )
        {
            try
            {
                var scoredItems = await _promptItemService.GetFullListAsync(
                    p => p.RangeName == rangeName && p.EvalAvgScore > 0,
                    p => p.Id,
                    Senparc.Ncf.Core.Enums.OrderingType.Ascending
                );

                if (scoredItems.Count == 0)
                {
                    return "No scored items found in this range.";
                }

                var modelScores = scoredItems
                    .GroupBy(p => p.ModelId)
                    .Select(g => new
                    {
                        ModelId = g.Key,
                        AvgScore = g.Average(p => (double)p.EvalAvgScore),
                        MaxScore = g.Max(p => (double)p.EvalMaxScore),
                        Count = g.Count()
                    })
                    .OrderByDescending(x => x.AvgScore)
                    .ToList();

                var analysis = "Model Performance Analysis:\n";
                foreach (var model in modelScores)
                {
                    analysis += $"- Model {model.ModelId}: Avg={model.AvgScore:F2}, Max={model.MaxScore:F2}, Count={model.Count}\n";
                }
                analysis += $"\nBest Model: {modelScores.First().ModelId}";
                return analysis;
            }
            catch (Exception ex)
            {
                return $"Error analyzing model scores: {ex.Message}";
            }
        }

        /// <summary>
        /// Creates exactly one optimized PromptRange version for the current request.
        /// </summary>
        /// <param name="optimizationRequestId">Optional request correlation identifier.</param>
        /// <param name="basePromptCode">The base prompt version to optimize.</param>
        /// <param name="optimizedContent">The generated prompt content.</param>
        /// <param name="modelId">The recommended model identifier.</param>
        /// <param name="temperature">The recommended generation temperature.</param>
        /// <param name="topP">The recommended top-p value.</param>
        /// <param name="maxTokens">The recommended token limit.</param>
        /// <param name="frequencyPenalty">The recommended frequency penalty.</param>
        /// <param name="presencePenalty">The recommended presence penalty.</param>
        /// <param name="improvementSummary">Optional summary shown to the user.</param>
        [KernelFunction, Description("Create exactly ONE new version per optimization task. Call at most once — duplicate calls are rejected without creating rows. First parameter may be empty.")]
        public async Task<string> CreateOptimizedPrompt(
            [Description("Optional: REQUEST_ID from task; leave empty if unsure — server uses active correlation id")] string optimizationRequestId,
            [Description("Base prompt code to optimize from")] string basePromptCode,
            [Description("Optimized prompt content")] string optimizedContent,
            [Description("Recommended model ID (based on historical scores)")] int modelId,
            [Description("Recommended temperature (0.0-2.0)")] float temperature,
            [Description("Recommended topP (0.0-1.0)")] float topP,
            [Description("Recommended maxTokens")] int maxTokens,
            [Description("Recommended frequencyPenalty (-2.0 to 2.0)")] float frequencyPenalty,
            [Description("Recommended presencePenalty (-2.0 to 2.0)")] float presencePenalty,
            [Description("Brief summary of what you improved (for the user)")] string improvementSummary = null
        )
        {
            try
            {
                var activeId = PromptOptimizationAgentBridge.TryGetActiveRequestId()?.Trim();
                var paramId = optimizationRequestId?.Trim();
                var rawHint = !string.IsNullOrEmpty(activeId) ? activeId : paramId;
                if (!_bridge.TryResolveRegisteredOptimizationKey(rawHint ?? string.Empty, out var rid))
                {
                    _logger.LogWarning(
                        "CreateOptimizedPrompt: no registered session (active={ActiveId}, param={ParamId})",
                        activeId, paramId);
                    return "Error: optimizationRequestId does not match this session. Leave optimizationRequestId empty, or paste the REQUEST_ID from the task exactly. Do not invent a GUID.";
                }

                _logger.LogInformation(
                    "CreateOptimizedPrompt: rid={Rid} (active={ActiveId}, param={ParamId}), basePromptCode={Code}",
                    rid, activeId, paramId, basePromptCode);

                if (_bridge.TryGetRecordedPromptCode(rid, out var existingCode))
                {
                    _logger.LogWarning(
                        "CreateOptimizedPrompt skipped (duplicate): rid={Rid}, existing={Code}",
                        rid, existingCode);
                    return $"Skipped: this optimization request already created version {existingCode}. Do not call CreateOptimizedPrompt again — the task is complete.";
                }

                var content = UnescapeJsonString(optimizedContent ?? "");

                var promptResult = await _promptItemService.GetWithVersionAsync(basePromptCode, isAvg: true);
                if (promptResult == null || promptResult.PromptItem == null)
                {
                    return $"Error: Base prompt '{basePromptCode}' not found.";
                }

                var originalItem = promptResult.PromptItem;

                if (!_bridge.TryClaimVersionInsert(rid))
                {
                    _logger.LogWarning("CreateOptimizedPrompt: insert slot already taken rid={Rid}", rid);
                    return "Skipped: a new version was already persisted for this optimization request (only one insert allowed).";
                }

                try
                {
                    var newPromptItemRequest = new PromptItem_AddRequest
                    {
                        Id = originalItem.Id,
                        RangeId = originalItem.RangeId,
                        ModelId = modelId,
                        Content = content,
                        Temperature = temperature,
                        TopP = topP,
                        MaxToken = maxTokens,
                        FrequencyPenalty = frequencyPenalty,
                        PresencePenalty = presencePenalty,
                        StopSequences = originalItem.StopSequences,
                        NumsOfResults = 1,
                        IsTopTactic = false,
                        IsNewTactic = false,
                        IsNewSubTactic = false,
                        IsNewAiming = true,
                        IsDraft = true,
                        Note = "🤖AI-Agent-Generated",
                        ExpectedResultsJson = originalItem.ExpectedResultsJson ?? string.Empty,
                        Prefix = originalItem.Prefix ?? string.Empty,
                        Suffix = originalItem.Suffix ?? string.Empty,
                        VariableDictJson = originalItem.VariableDictJson ?? string.Empty,
                        isAIGrade = false
                    };

                    var newPromptItem = await _promptItemService.AddPromptItemAsync(newPromptItemRequest).ConfigureAwait(false);
                    var proposalItem = await _promptItemService
                        .GetBestPromptAsync(newPromptItem.FullVersion, isAvg: true)
                        .ConfigureAwait(false);
                    var ownerId = PromptOptimizationAgentBridge.TryGetActiveAdminUserId();
                    if (ownerId <= 0)
                    {
                        await _promptItemService.DeleteObjectAsync(proposalItem).ConfigureAwait(false);
                        return "Error: the optimization request has no trusted administrator owner.";
                    }

                    var proposal = await _promptProposalService
                        .CreateAsync(
                            proposalItem,
                            basePromptCode,
                            basePromptCode,
                            ownerId,
                            "Optimize Prompt content and model parameters")
                        .ConfigureAwait(false);

                    _bridge.RecordCreatedPrompt(
                        rid,
                        newPromptItem.FullVersion,
                        newPromptItem.Content,
                        temperature,
                        topP,
                        maxTokens,
                        frequencyPenalty,
                        presencePenalty,
                        improvementSummary);
                    _logger.LogInformation(
                        "CreateOptimizedPrompt: proposal created {FullVersion}, ChangeSetId={ChangeSetId}",
                        newPromptItem.FullVersion,
                        proposal.ChangeSetId);
                    return $"Proposal created: {newPromptItem.FullVersion}, ChangeSetId={proposal.ChangeSetId}. Approval and promotion are required before publication.";
                }
                catch (Exception)
                {
                    _bridge.ReleaseVersionInsertClaim(rid);
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreateOptimizedPrompt failed for basePromptCode={Code}", basePromptCode);
                return $"Error creating optimized prompt: {ex.Message}";
            }
        }

        /// <summary>
        /// Executes a PromptRange shoot test for a prompt version.
        /// </summary>
        /// <param name="promptCode">The prompt version to test.</param>
        /// <returns>A formatted shoot-test result or an error message.</returns>
        [KernelFunction, Description("Execute a shoot test on the prompt")]
        public async Task<string> ExecuteShootTest(
            [Description("The prompt code to test")] string promptCode
        )
        {
            try
            {
                // get PromptItem
                var promptResult = await _promptItemService.GetWithVersionAsync(promptCode, isAvg: true);
                if (promptResult == null || promptResult.PromptItem == null)
                {
                    return $"Error: Prompt '{promptCode}' not found.";
                }

                var promptItem = promptResult.PromptItem;

                //Legacy comment translated to English.
                var shootResult = await _promptResultService.SenparcGenerateResultAsync(
                    _promptItemService.Mapper.Map<Senparc.Xncf.PromptRange.Models.DatabaseModel.Dto.PromptItemDto>(promptItem),
                    userMessage: null,
                    chatHistory: null
                );

                return $"Shoot test completed! Result ID: {shootResult.Id}, Output length: {shootResult.ResultString?.Length ?? 0} characters.";
            }
            catch (Exception ex)
            {
                return $"Error executing shoot test: {ex.Message}";
            }
        }

        /// <summary>
        /// Scores the latest shoot result for a prompt using the configured AI grader.
        /// </summary>
        /// <param name="promptCode">The prompt version whose latest result is graded.</param>
        /// <returns>A formatted grading result or an error message.</returns>
        [KernelFunction, Description("Execute AI scoring on the shoot result")]
        public async Task<string> ExecuteAIGrade(
            [Description("The prompt code to grade")] string promptCode
        )
        {
            try
            {
                // get PromptItem
                var promptResult = await _promptItemService.GetWithVersionAsync(promptCode, isAvg: true);
                if (promptResult == null || promptResult.PromptItem == null)
                {
                    return $"Error: Prompt '{promptCode}' not found.";
                }

                var promptItem = promptResult.PromptItem;

                //Legacy comment translated to English.
                var promptResults = await _promptResultService.GetByItemId(promptItem.Id);
                if (promptResults == null || promptResults.Count == 0)
                {
                    return "Error: No shoot results found for this prompt. Please execute a shoot test first.";
                }

                var latestResult = promptResults.OrderByDescending(r => r.Id).First();

                //Legacy comment translated to English.
                var expectedResultsJson = promptItem.ExpectedResultsJson;
                if (string.IsNullOrWhiteSpace(expectedResultsJson))
                {
                    return "Error: No expected results configured for this prompt.";
                }

                //Legacy comment translated to English.
                await _promptResultService.RobotScoringAsync(
                    latestResult.Id,
                    isRefresh: false,
                    expectedResultsJson
                );

                //Legacy comment translated to English.
                await _promptResultService.UpdateEvalScoreAsync(promptItem.Id);

                //Legacy comment translated to English.
                var updatedPromptResult = await _promptItemService.GetWithVersionAsync(promptCode, isAvg: true);
                var updatedItem = updatedPromptResult.PromptItem;

                return $"AI grading completed! Average Score: {updatedItem.EvalAvgScore}, Max Score: {updatedItem.EvalMaxScore}";
            }
            catch (Exception ex)
            {
                return $"Error executing AI grade: {ex.Message}";
            }
        }
    }
}
