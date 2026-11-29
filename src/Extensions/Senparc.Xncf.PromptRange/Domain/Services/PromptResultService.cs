/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: PromptResultService.cs
    File description: Related implementation.

    Created by: Senparc - 20231021

    Modified by: Senparc - 20260702
    Change description: v0.11.0-preview2 synchronize changes within the master/main baseline and complete recursive dependency version handling

    Modified by: Senparc - 20260705
    Change description: v0.16.3-preview2 Updated module behavior and related support.

    Modified by: Senparc - 20260705
    Change description: v0.16.4-preview3 Updated module behavior and related support.

    Modified by: Senparc - 20260707
    Change description: v0.16.5-preview4 Updated module behavior and related support.

    Modified by: Senparc - 20260715
    Change description: v0.16.5-preview4 Updated module behavior and related support.

    Modified by: Senparc - 20260817
    Change description: v0.19.3 Updated module behavior and related support.

    Modified by: Senparc - 20260822
    Change description: v0.19.3 Updated module behavior and related support.

    Modified by: Senparc - 20261021
    Change description: v0.20.0 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.20.8 add AITokenUsageRecorder and related services for token usage tracking

    Modified by: Senparc - 20261105
    Change description: v0.20.14 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.20.16 Localized PromptRange administration and runtime surfaces

    Modified by: Senparc - 20261124
    Change description: v0.20.17 Improved PromptRange localization consistency and prompt tooling behavior.

    Modified by: Senparc - 20261127
    Change description: v0.20.17.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;
using OpenAI.Audio;
using OpenAI.Embeddings;
using Senparc.AI;
using Senparc.AI.AgentKernel;
using Senparc.AI.AgentKernel.Handlers;
using Senparc.AI.Entities;
using Senparc.AI.Interfaces;
using Senparc.CO2NET.Cache;
using Senparc.CO2NET.Extensions;
using Senparc.CO2NET.Helpers;
using Senparc.CO2NET.Trace;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Xncf.AIKernel.Domain.Models;
using Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.AIKernel.Models;
using Senparc.Xncf.PromptRange.Domain.Models.DatabaseModel;
using Senparc.Xncf.PromptRange.Models;
using Senparc.Xncf.PromptRange.Models.DatabaseModel.Dto;
using Senparc.Xncf.PromptRange.OHS.Local.PL.Request;
using Senparc.Xncf.PromptRange.OHS.Local.PL.Response;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Net;
using System.Net.Http;
using System.Net.Security;
using System.Security.Authentication;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.PromptRange.Domain.Services
{
    public class PromptResultService : ServiceBase<PromptResult>
    {
        private const string TextToImageResultTypeTag = "TextToImage";
        private const string TextToSpeechResultTypeTag = "TextToSpeech";
        private const string SpeechToTextResultTypeTag = "SpeechToText";
        private const string TextEmbeddingResultTypeTag = "TextEmbedding";
        private const string TextToImageStorageTypeLocal = "LocalFile";
        private const string TextToImageStorageTypeRemote = "RemoteUrl";
        private const string TextToImageStorageTypeNone = "None";
        private const string PromptAudioStorageTypeLocal = "LocalFile";
        private const string PromptAudioStorageTypeNone = "None";
        private const int DefaultTextToImageWidth = 1024;
        private const int DefaultTextToImageHeight = 1024;
        private const int DefaultEmbeddingSearchTopK = 3;
        private const int MaxEmbeddingSearchTopK = 20;
        private const int MinimumOllamaThinkingTokenBudget = 512;
        private static long _embeddingSourceCounter = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        private static readonly JsonSerializerOptions PromptResultJsonSerializerOptions = new(JsonSerializerDefaults.Web);

        // private readonly RepositoryBase<PromptItem> _promptItemRepository;
        private readonly PromptItemService _promptItemService;
        private readonly PromptRangeService _promptRangeService;
        private readonly LlModelService _llModelService;
        private readonly PromptResultChatService _promptResultChatService;
        private readonly Lazy<AIModelService> _aiModelService;
        private readonly Lazy<AIVectorService> _aiVectorService;

        /// <summary>
        /// Initializes prompt-result persistence and AI execution dependencies.
        /// </summary>
        /// <param name="repo">Repository for prompt-result records.</param>
        /// <param name="serviceProvider">Dependency-injection provider used by the base service.</param>
        /// <param name="promptItemService">Service used to resolve prompt definitions.</param>
        /// <param name="promptRangeService">Service used to resolve PromptRange metadata.</param>
        /// <param name="llModelService">Service used for legacy model operations.</param>
        /// <param name="promptResultChatService">Service used for chat history operations.</param>
        /// <param name="aiModelService">Lazy AI model service.</param>
        /// <param name="aiVectorService">Lazy vector service.</param>
        public PromptResultService(
            IRepositoryBase<PromptResult> repo,
            IServiceProvider serviceProvider,
            PromptItemService promptItemService,
            PromptRangeService promptRangeService,
            LlModelService llModelService,
            PromptResultChatService promptResultChatService,
            Lazy<AIModelService> aiModelService,
            Lazy<AIVectorService> aiVectorService) : base(repo,
            serviceProvider)
        {
            _promptItemService = promptItemService;
            _promptRangeService = promptRangeService;
            _llModelService = llModelService;
            _promptResultChatService = promptResultChatService;
            _aiModelService = aiModelService;
            _aiVectorService = aiVectorService;
        }


        /// <summary>
        /// Retrieves all generated results for one prompt item in ascending identifier order.
        /// </summary>
        /// <param name="promptItemId">The prompt-item identifier.</param>
        /// <returns>A task containing mapped prompt-result DTOs.</returns>
        public async Task<List<PromptResultDto>> GetByItemId(int promptItemId)
        {
            // var promptItem = await _promptItemService.GetObjectAsync(p => p.Id == promptItemId)
            //Legacy comment translated to English.

            var resultList = (await this.GetFullListAsync(
                p => p.PromptItemId == promptItemId,
                p => p.Id,
                OrderingType.Ascending));

            var dtoList = resultList
                .Select(p => this.Mapper.Map<PromptResultDto>(p))
                .ToList();

            return dtoList;
        }

        /// <summary>
        /// Executes a prompt item using its model configuration and persists the generated result
        /// when requested. The method dispatches by model type for chat, image, speech, transcription,
        /// and embedding operations and can stream chat updates to the caller.
        /// </summary>
        /// <param name="promptItem">The prompt definition, model binding, parameters, and expected-result metadata.</param>
        /// <param name="userMessage">Optional user input appended to the prompt execution.</param>
        /// <param name="chatHistory">Optional prior chat messages.</param>
        /// <param name="onStreamEvent">Optional callback receiving streamed output events.</param>
        /// <param name="executionOptions">Optional persistence and execution behavior.</param>
        /// <returns>A task containing the generated prompt-result DTO.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the prompt/model configuration is missing, invalid, or the selected AI operation fails.</exception>
        public async Task<PromptResultDto> SenparcGenerateResultAsync(
            PromptItemDto promptItem,
            string userMessage = null,
            List<ChatMessageDto> chatHistory = null,
            Action<PromptResultStreamEvent> onStreamEvent = null,
            PromptExecutionOptions executionOptions = null)
        {
            //Legacy comment translated to English.
            //Legacy comment translated to English.
            //{promptItem.Content}";
            string completionPrompt = $@"{promptItem.Content}";

            //Legacy comment translated to English.
            var promptParameter = new ChatOptions()
            {
                Instructions = completionPrompt,
                MaxOutputTokens = promptItem.MaxToken > 0 ? promptItem.MaxToken : 2000,
                Temperature = promptItem.Temperature,
                TopP = promptItem.TopP,
                FrequencyPenalty = promptItem.FrequencyPenalty,
                PresencePenalty = promptItem.PresencePenalty,
                StopSequences = (promptItem.StopSequences ?? "[]").GetObject<List<string>>() ?? new List<string>(),
            };

            //Legacy comment translated to English.
            //Legacy comment translated to English.
            string systemMessage = completionPrompt;
            if (!string.IsNullOrWhiteSpace(promptItem.VariableDictJson) &&
                !string.IsNullOrWhiteSpace(promptItem.Prefix) &&
                !string.IsNullOrWhiteSpace(promptItem.Suffix))
            {
                //Legacy comment translated to English.
                var variableDict = (promptItem.VariableDictJson ?? "{}").GetObject<Dictionary<string, string>>()
                    ?? new Dictionary<string, string>();
                foreach (var (key, value) in variableDict)
                {
                    //Legacy comment translated to English.
                    // for example：{{$variableName}} -> actualValue
                    string placeholder = $"{promptItem.Prefix}{key}{promptItem.Suffix}";
                    systemMessage = systemMessage.Replace(placeholder, value ?? string.Empty);
                }
            }

            var hasUserMessage = !string.IsNullOrWhiteSpace(userMessage);
            var normalizedUserMessage = hasUserMessage ? userMessage : null;

            //Legacy comment translated to English.
            promptParameter.Instructions = hasUserMessage ? systemMessage : null;

            //Legacy comment translated to English.
            var model = promptItem.AIModelDto
                ?? (promptItem.ModelId <= 0
                    ? BuildModelDtoFromDefaultSetting(Senparc.AI.Config.SenparcAiSetting as SenparcAiSetting)
                    : null)
                ?? throw new NcfExceptionBase($"找不到 PromptItem（{promptItem.FullVersion}）对应的 AI 模型配置");

            #region Legacy section

            var history = BuildChatMessagesFromDto(chatHistory);

            if (!string.IsNullOrWhiteSpace(promptItem.VariableDictJson))
            {
                //Legacy comment translated to English.
                if (string.IsNullOrWhiteSpace(promptItem.Prefix) || string.IsNullOrWhiteSpace(promptItem.Suffix))
                {
                    throw new NcfExceptionBase("前后缀不能为空");
                }
            }

            #endregion
            UsageDetails streamUsageDetails = null;
            var dt1 = SystemTime.Now;
            void HandleStreamUpdate(AgentResponseUpdate update)
            {
                if (update == null)
                {
                    return;
                }

                var streamedText = GetAgentResponseUpdateText(update);
                if (!string.IsNullOrEmpty(streamedText) && onStreamEvent != null)
                {
                    onStreamEvent(new PromptResultStreamEvent
                    {
                        EventType = "chunk",
                        Text = streamedText,
                        IsFinal = false
                    });
                }

                if (update.Contents?.FirstOrDefault(z => z is UsageContent) is UsageContent usageContent
                    && usageContent.Details != null)
                {
                    streamUsageDetails = usageContent.Details;
                }
            }

            //Legacy comment translated to English.
            var runPrompt = hasUserMessage ? normalizedUserMessage : systemMessage;
            if (string.IsNullOrWhiteSpace(runPrompt))
            {
                throw new NcfExceptionBase("Prompt 内容不能为空");
            }

            switch (model.ConfigModelType)
            {
                case ConfigModelType.TextToImage:
                    return await ExecuteTextToImageAsync(
                        promptItem,
                        model,
                        runPrompt,
                        onStreamEvent);
                case ConfigModelType.TextToSpeech:
                    return await ExecuteTextToSpeechAsync(
                        promptItem,
                        model,
                        runPrompt,
                        executionOptions,
                        onStreamEvent);
                case ConfigModelType.SpeechToText:
                case ConfigModelType.SpeechRecognition:
                    return await ExecuteSpeechToTextAsync(
                        promptItem,
                        model,
                        executionOptions,
                        onStreamEvent);
                case ConfigModelType.TextEmbedding:
                    return await ExecuteTextEmbeddingAsync(
                        promptItem,
                        model,
                        runPrompt,
                        executionOptions,
                        onStreamEvent);
                case ConfigModelType.Chat:
                    break;
                default:
                    throw new NcfExceptionBase(
                        $"PromptRange 当前暂不支持 {model.ConfigModelType} 类型模型打靶。已支持：Chat、TextToImage、TextToSpeech、SpeechToText、TextEmbedding。");
            }

            var generateScene = $"PromptRange.Generate#{CreateTraceToken()}";
            var (aiOutput, usageFromResponse) = await ExecuteChatWithDefaultFallbackAsync(
                model,
                promptParameter,
                $"PromptRange_{promptItem.Id}",
                runPrompt,
                history,
                generateScene,
                onStreamEvent == null ? null : HandleStreamUpdate);
            var usageInfo = PromptUsageHelper.ResolveUsage(streamUsageDetails ?? usageFromResponse);
            var promptCostToken = usageInfo.PromptTokens;
            var resultCostToken = usageInfo.CompletionTokens;

            //Legacy comment translated to English.
            var isChatMode = hasUserMessage;
            var resultMode = isChatMode ? ResultMode.Chat : ResultMode.Single;

            //Legacy comment translated to English.
            var promptResult = new PromptResult(
                promptItem.ModelId, aiOutput, SystemTime.DiffTotalMS(dt1),
                -1, -1, -1, TestType.Text,
                promptCostToken, resultCostToken, promptCostToken + resultCostToken,
                promptItem.FullVersion, promptItem.Id,
                resultMode,
                isChatMode ? systemMessage : null); //Legacy comment translated to English.

            if (executionOptions?.PersistResult != false)
            {
                await base.SaveObjectAsync(promptResult);
            }

            //Legacy comment translated to English.
            if (executionOptions?.PersistResult != false &&
                isChatMode && !string.IsNullOrWhiteSpace(normalizedUserMessage) && !string.IsNullOrWhiteSpace(aiOutput))
            {
                var chatMessages = new List<ChatMessageDto>();

                //Legacy comment translated to English.
                if (chatHistory != null && chatHistory.Count > 0)
                {
                    chatMessages.AddRange(chatHistory);
                }

                //Legacy comment translated to English.
                chatMessages.Add(new ChatMessageDto { Role = "user", Content = normalizedUserMessage });
                chatMessages.Add(new ChatMessageDto { Role = "assistant", Content = aiOutput });

                await _promptResultChatService.AddChatMessagesAsync(promptResult.Id, chatMessages);
            }

            //Legacy comment translated to English.
            if (executionOptions?.PersistResult != false &&
                promptItem.isAIGrade && !string.IsNullOrWhiteSpace(promptItem.ExpectedResultsJson))
            {
                await this.RobotScoringAsync(promptResult.Id, false, promptItem.ExpectedResultsJson);
            }

            if (onStreamEvent != null)
            {
                onStreamEvent(new PromptResultStreamEvent
                {
                    EventType = "final",
                    PromptResultId = executionOptions?.PersistResult == false ? null : promptResult.Id,
                    Text = aiOutput,
                    IsFinal = true,
                    PromptTokens = promptCostToken,
                    CompletionTokens = resultCostToken,
                    TotalTokens = usageInfo.TotalTokens,
                    ResponseMilliseconds = (int)Math.Round(promptResult.CostTime)
                });
            }

            var response = this.Mapper.Map<PromptResultDto>(promptResult);
            if (executionOptions?.PersistResult == false)
            {
                response.Id = 0;
            }

            return response;
        }

        /// <summary>
        /// Generates an image from a prompt, persists the structured result, optionally scores it,
        /// and emits a final stream event.
        /// </summary>
        /// <param name="promptItem">The prompt definition and persistence metadata.</param>
        /// <param name="model">The image-capable AI model configuration.</param>
        /// <param name="runPrompt">The text sent to the image model.</param>
        /// <param name="onStreamEvent">An optional callback for the final result event.</param>
        /// <returns>A task containing the persisted image-generation result DTO.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when image generation returns no usable image or the AI call fails.</exception>
        private async Task<PromptResultDto> ExecuteTextToImageAsync(
            PromptItemDto promptItem,
            AIModelDto model,
            string runPrompt,
            Action<PromptResultStreamEvent> onStreamEvent)
        {
            var textToImageScene = $"PromptRange.TextToImage#{CreateTraceToken()}";
            var dt1 = SystemTime.Now;
            PromptTextToImageResultPayload payload;

            try
            {
                payload = await GenerateTextToImagePayloadViaAgentKernelAsync(
                    promptItem,
                    model,
                    runPrompt,
                    textToImageScene);
            }
            catch (NcfExceptionBase)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw BuildAiCallException(ex, model, textToImageScene);
            }

            if (string.IsNullOrWhiteSpace(payload.ImageUrl))
            {
                throw new NcfExceptionBase("图像生成成功，但未返回可访问的图片地址（ImageBytes / ImageUri 均为空）");
            }

            var promptCostToken = EstimateTokenCount(runPrompt);
            var resultCostToken = EstimateTokenCount(payload.RevisedPrompt);
            var totalCostToken = promptCostToken + resultCostToken;
            var costTime = SystemTime.DiffTotalMS(dt1);
            var resultString = JsonSerializer.Serialize(payload, PromptResultJsonSerializerOptions);

            var promptResult = new PromptResult(
                promptItem.ModelId,
                resultString,
                costTime,
                -1,
                -1,
                -1,
                TestType.Graph,
                promptCostToken,
                resultCostToken,
                totalCostToken,
                promptItem.FullVersion,
                promptItem.Id,
                ResultMode.Single,
                null);

            await base.SaveObjectAsync(promptResult);

            SenparcTrace.SendCustomLog(
                "PromptRange.AI.Attempt",
                $"{textToImageScene} 请求成功。PromptTokens={promptCostToken}, CompletionTokens={resultCostToken}, TotalTokens={totalCostToken}, Storage={payload.StorageType}");

            if (promptItem.isAIGrade && !string.IsNullOrWhiteSpace(promptItem.ExpectedResultsJson))
            {
                await this.RobotScoringAsync(promptResult.Id, false, promptItem.ExpectedResultsJson);
            }

            if (onStreamEvent != null)
            {
                onStreamEvent(new PromptResultStreamEvent
                {
                    EventType = "final",
                    PromptResultId = promptResult.Id,
                    Text = resultString,
                    IsFinal = true,
                    PromptTokens = promptCostToken,
                    CompletionTokens = resultCostToken,
                    TotalTokens = totalCostToken,
                    ResponseMilliseconds = (int)Math.Round(costTime)
                });
            }

            return this.Mapper.Map<PromptResultDto>(promptResult);
        }

        /// <summary>
        /// Generates an image payload through the AgentKernel path and retries once with
        /// a compatibility HTTP client when the model and exception indicate a transport issue.
        /// </summary>
        /// <param name="promptItem">The prompt definition used to identify the runner.</param>
        /// <param name="model">The image-capable AI model configuration.</param>
        /// <param name="prompt">The image-generation prompt.</param>
        /// <param name="scene">The diagnostic scene identifier.</param>
        /// <returns>A task containing the generated image payload.</returns>
        private async Task<PromptTextToImageResultPayload> GenerateTextToImagePayloadViaAgentKernelAsync(
            PromptItemDto promptItem,
            AIModelDto model,
            string prompt,
            string scene)
        {
            try
            {
                return await GenerateTextToImagePayloadViaAgentKernelCoreAsync(
                    promptItem,
                    model,
                    prompt,
                    scene,
                    null);
            }
            catch (Exception ex) when (ShouldRetryTextToImageWithCompatClient(model, ex))
            {
                SenparcTrace.SendCustomLog(
                    "PromptRange.AI.Retry",
                    $"{scene} 检测到 SSL/传输层连接重置，使用兼容 HttpClient（HTTP/1.1 + TLS12/13）重试一次。Model={BuildModelDiagnosticInfo(model)}");

                using var compatibilityHttpClient = CreateTextToImageCompatibilityHttpClient();
                return await GenerateTextToImagePayloadViaAgentKernelCoreAsync(
                    promptItem,
                    model,
                    prompt,
                    scene,
                    compatibilityHttpClient);
            }
        }

        /// <summary>
        /// Executes one image-generation attempt, optionally using a caller-supplied HTTP client,
        /// and converts the provider response into the persisted payload shape.
        /// </summary>
        /// <param name="promptItem">The prompt definition used to identify the runner.</param>
        /// <param name="model">The image-capable AI model configuration.</param>
        /// <param name="prompt">The image-generation prompt.</param>
        /// <param name="scene">The diagnostic scene identifier.</param>
        /// <param name="httpClient">An optional compatibility HTTP client.</param>
        /// <returns>A task containing the generated image payload.</returns>
        private async Task<PromptTextToImageResultPayload> GenerateTextToImagePayloadViaAgentKernelCoreAsync(
            PromptItemDto promptItem,
            AIModelDto model,
            string prompt,
            string scene,
            HttpClient httpClient)
        {
            //Legacy comment translated to English.
            var aiSettings = _aiModelService.Value.BuildSenparcAiSetting(model, null);
            var runnerName = $"PromptRange_{promptItem.Id}";
            SenparcTrace.SendCustomLog(
                "PromptRange.AI.Attempt",
                $"{scene} 开始请求。Runner={runnerName}, Model={BuildModelDiagnosticInfo(model)}");

            var handler = httpClient == null
                ? new AgentAiHandler(aiSettings)
                : new AgentAiHandler(aiSettings, null, null, httpClient, false);

            var iWantToRun = handler
                .IWantTo(aiSettings)
                .ConfigImageModel(runnerName)
                .BuildKernel();

            var kernel = iWantToRun?.Kernel
                ?? throw new NcfExceptionBase("TextToImage 调用失败：Kernel 未创建成功");

            var imageResult = await kernel.ImageGenerationAsync(
                prompt,
                DefaultTextToImageWidth,
                DefaultTextToImageHeight);

            var generatedImage = imageResult?.Value
                ?? throw BuildAiCallException(
                    new Exception("ImageGenerationAsync 未返回有效结果（Value 为 null）"),
                    model,
                    scene);

            return await BuildTextToImagePayloadAsync(
                prompt,
                generatedImage.RevisedPrompt,
                generatedImage.ImageBytes,
                generatedImage.ImageUri);
        }

        /// <summary>
        /// Determines whether an image-generation exception qualifies for the compatibility-client retry path.
        /// </summary>
        /// <param name="model">The model configuration associated with the failed request.</param>
        /// <param name="ex">The exception raised by the failed request.</param>
        /// <returns><see langword="true"/> when the platform and transport failure are retryable.</returns>
        private static bool ShouldRetryTextToImageWithCompatClient(AIModelDto model, Exception ex)
        {
            if (model == null || ex == null)
            {
                return false;
            }

            if (model.AiPlatform != AiPlatform.AzureOpenAI && model.AiPlatform != AiPlatform.NeuCharAI)
            {
                return false;
            }

            return ContainsSslTransportError(ex);
        }

        /// <summary>
        /// Creates an HTTP/1.1-compatible client configured for TLS 1.2/1.3 and bounded connection timeouts.
        /// </summary>
        /// <returns>A configured compatibility HTTP client.</returns>
        private static HttpClient CreateTextToImageCompatibilityHttpClient()
        {
            var socketsHandler = new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                ConnectTimeout = TimeSpan.FromSeconds(20),
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                SslOptions = new SslClientAuthenticationOptions
                {
                    EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13
                }
            };

            return new HttpClient(socketsHandler)
            {
                Timeout = TimeSpan.FromSeconds(120),
                DefaultRequestVersion = HttpVersion.Version11,
                DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower
            };
        }

        /// <summary>
        /// Converts prompt text to speech, stores the generated audio under application data,
        /// persists the structured result, and emits a final stream event.
        /// </summary>
        /// <param name="promptItem">The prompt definition and persistence metadata.</param>
        /// <param name="model">The text-to-speech model configuration.</param>
        /// <param name="runPrompt">The text to synthesize.</param>
        /// <param name="executionOptions">Optional voice, format, and speed settings.</param>
        /// <param name="onStreamEvent">An optional callback for the final result event.</param>
        /// <returns>A task containing the persisted speech result DTO.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when audio generation returns no usable bytes or the AI call fails.</exception>
        private async Task<PromptResultDto> ExecuteTextToSpeechAsync(
            PromptItemDto promptItem,
            AIModelDto model,
            string runPrompt,
            PromptExecutionOptions executionOptions,
            Action<PromptResultStreamEvent> onStreamEvent)
        {
            var scene = $"PromptRange.TextToSpeech#{CreateTraceToken()}";
            var dt1 = SystemTime.Now;

            var voice = NormalizeTextToSpeechVoice(executionOptions?.TextToSpeech?.Voice);
            var format = NormalizeTextToSpeechFormat(executionOptions?.TextToSpeech?.Format);
            var speedRatio = NormalizeTextToSpeechSpeed(executionOptions?.TextToSpeech?.SpeedRatio);

            PromptTextToSpeechResultPayload payload;
            try
            {
                var aiSettings = _aiModelService.Value.BuildSenparcAiSetting(model, null);
                var runnerName = $"PromptRange_{promptItem.Id}";
                SenparcTrace.SendCustomLog(
                    "PromptRange.AI.Attempt",
                    $"{scene} 开始请求。Runner={runnerName}, Model={BuildModelDiagnosticInfo(model)}, Voice={voice}, Format={format}, Speed={speedRatio}");

                var iWantToRun = new AgentAiHandler(aiSettings)
                    .IWantTo(aiSettings)
                    .ConfigTextToSpeechModel(runnerName)
                    .BuildKernel();

                var audioData = await iWantToRun.RunTextToSpeechAsync(runPrompt, voice, format, speedRatio: speedRatio);
                var audioBytes = audioData?.ToArray();
                if (audioBytes == null || audioBytes.Length == 0)
                {
                    throw new NcfExceptionBase("TTS 调用成功，但未返回有效音频内容");
                }

                var extension = NormalizeAudioExtensionByFormat(format);
                var localRelativePath = await SavePromptAudioToAppDataAsync(
                    audioBytes,
                    "TextToSpeech",
                    extension,
                    "tts");

                payload = new PromptTextToSpeechResultPayload
                {
                    Text = runPrompt,
                    Voice = voice,
                    Format = format,
                    SpeedRatio = speedRatio,
                    LocalRelativePath = localRelativePath,
                    AudioUrl = BuildPromptAudioApiUrl(localRelativePath),
                    ContentType = DetectAudioContentType(extension),
                    StorageType = PromptAudioStorageTypeLocal,
                    AudioBytesLength = audioBytes.LongLength
                };
            }
            catch (NcfExceptionBase)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw BuildAiCallException(ex, model, scene);
            }

            var promptCostToken = EstimateTokenCount(runPrompt);
            var resultCostToken = EstimateTokenCount(runPrompt);
            var totalCostToken = promptCostToken + resultCostToken;
            var costTime = SystemTime.DiffTotalMS(dt1);
            var resultString = JsonSerializer.Serialize(payload, PromptResultJsonSerializerOptions);

            var promptResult = new PromptResult(
                promptItem.ModelId,
                resultString,
                costTime,
                -1,
                -1,
                -1,
                TestType.Voice,
                promptCostToken,
                resultCostToken,
                totalCostToken,
                promptItem.FullVersion,
                promptItem.Id,
                ResultMode.Single,
                null);

            await base.SaveObjectAsync(promptResult);

            if (promptItem.isAIGrade && !string.IsNullOrWhiteSpace(promptItem.ExpectedResultsJson))
            {
                await this.RobotScoringAsync(promptResult.Id, false, promptItem.ExpectedResultsJson);
            }

            if (onStreamEvent != null)
            {
                onStreamEvent(new PromptResultStreamEvent
                {
                    EventType = "final",
                    PromptResultId = promptResult.Id,
                    Text = resultString,
                    IsFinal = true,
                    PromptTokens = promptCostToken,
                    CompletionTokens = resultCostToken,
                    TotalTokens = totalCostToken,
                    ResponseMilliseconds = (int)Math.Round(costTime)
                });
            }

            return this.Mapper.Map<PromptResultDto>(promptResult);
        }

        /// <summary>
        /// Resolves an uploaded or encoded audio source, transcribes it through the configured
        /// speech model, persists the transcript payload, and emits a final stream event.
        /// </summary>
        /// <param name="promptItem">The prompt definition and persistence metadata.</param>
        /// <param name="model">The speech-to-text model configuration.</param>
        /// <param name="executionOptions">Optional audio source and language settings.</param>
        /// <param name="onStreamEvent">An optional callback for the final result event.</param>
        /// <returns>A task containing the persisted transcription result DTO.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the audio source or transcription result is invalid.</exception>
        private async Task<PromptResultDto> ExecuteSpeechToTextAsync(
            PromptItemDto promptItem,
            AIModelDto model,
            PromptExecutionOptions executionOptions,
            Action<PromptResultStreamEvent> onStreamEvent)
        {
            var scene = $"PromptRange.SpeechToText#{CreateTraceToken()}";
            var dt1 = SystemTime.Now;

            var sttOptions = executionOptions?.SpeechToText;
            var (audioPath, audioRelativePath, audioFileName, audioContentType, audioBytesLength) =
                await ResolveSpeechToTextAudioAsync(sttOptions);

            PromptSpeechToTextResultPayload payload;
            try
            {
                var aiSettings = _aiModelService.Value.BuildSenparcAiSetting(model, null);
                var runnerName = $"PromptRange_{promptItem.Id}";
                SenparcTrace.SendCustomLog(
                    "PromptRange.AI.Attempt",
                    $"{scene} 开始请求。Runner={runnerName}, Model={BuildModelDiagnosticInfo(model)}, Audio={audioFileName}");

                var iWantToRun = new AgentAiHandler(aiSettings)
                    .IWantTo(aiSettings)
                    .ConfigSpeechToTextModel(runnerName)
                    .BuildKernel();

                var options = new AudioTranscriptionOptions
                {
                    Language = string.IsNullOrWhiteSpace(sttOptions?.Language) ? null : sttOptions.Language.Trim()
                };

                var sttResult = await iWantToRun.Kernel.SpeechToTextAsync(audioPath, options);
                var transcript = sttResult?.Value?.Text ?? string.Empty;
                if (string.IsNullOrWhiteSpace(transcript))
                {
                    throw new NcfExceptionBase("STT 调用成功，但未返回识别文本");
                }

                payload = new PromptSpeechToTextResultPayload
                {
                    Transcript = transcript,
                    Language = sttResult?.Value?.Language ?? options.Language ?? string.Empty,
                    Duration = sttResult?.Value?.Duration?.ToString(),
                    SourceAudioFileName = audioFileName,
                    SourceAudioLocalRelativePath = audioRelativePath,
                    SourceAudioUrl = BuildPromptAudioApiUrl(audioRelativePath),
                    SourceAudioContentType = audioContentType,
                    SourceAudioBytesLength = audioBytesLength,
                    TokenStatSource = "Estimated"
                };
            }
            catch (NcfExceptionBase)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw BuildAiCallException(ex, model, scene);
            }

            var promptCostToken = 0;
            var resultCostToken = EstimateTokenCount(payload.Transcript);
            var totalCostToken = promptCostToken + resultCostToken;
            var costTime = SystemTime.DiffTotalMS(dt1);
            var resultString = JsonSerializer.Serialize(payload, PromptResultJsonSerializerOptions);

            var promptResult = new PromptResult(
                promptItem.ModelId,
                resultString,
                costTime,
                -1,
                -1,
                -1,
                TestType.Voice,
                promptCostToken,
                resultCostToken,
                totalCostToken,
                promptItem.FullVersion,
                promptItem.Id,
                ResultMode.Single,
                null);

            await base.SaveObjectAsync(promptResult);

            if (promptItem.isAIGrade && !string.IsNullOrWhiteSpace(promptItem.ExpectedResultsJson))
            {
                await this.RobotScoringAsync(promptResult.Id, false, promptItem.ExpectedResultsJson);
            }

            if (onStreamEvent != null)
            {
                onStreamEvent(new PromptResultStreamEvent
                {
                    EventType = "final",
                    PromptResultId = promptResult.Id,
                    Text = resultString,
                    IsFinal = true,
                    PromptTokens = promptCostToken,
                    CompletionTokens = resultCostToken,
                    TotalTokens = totalCostToken,
                    ResponseMilliseconds = (int)Math.Round(costTime)
                });
            }

            return this.Mapper.Map<PromptResultDto>(promptResult);
        }

        /// <summary>
        /// Upserts prompt text into the configured vector store, optionally performs a similarity
        /// search, persists the embedding payload, and emits a final stream event.
        /// </summary>
        /// <param name="promptItem">The prompt definition and persistence metadata.</param>
        /// <param name="model">The text-embedding model configuration.</param>
        /// <param name="runPrompt">The source text to embed.</param>
        /// <param name="executionOptions">Optional vector database, collection, and search settings.</param>
        /// <param name="onStreamEvent">An optional callback for the final result event.</param>
        /// <returns>A task containing the persisted embedding result DTO.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the source text, vector database, or embedding operation is invalid.</exception>
        private async Task<PromptResultDto> ExecuteTextEmbeddingAsync(
            PromptItemDto promptItem,
            AIModelDto model,
            string runPrompt,
            PromptExecutionOptions executionOptions,
            Action<PromptResultStreamEvent> onStreamEvent)
        {
            var scene = $"PromptRange.TextEmbedding#{CreateTraceToken()}";
            var dt1 = SystemTime.Now;

            if (string.IsNullOrWhiteSpace(runPrompt))
            {
                throw new NcfExceptionBase("TextEmbedding 执行内容不能为空");
            }

            var embeddingOptions = executionOptions?.TextEmbedding ?? new PromptTextEmbeddingExecutionOptions();
            var vectorDbId = embeddingOptions.VectorDbId ?? 0;
            if (vectorDbId <= 0)
            {
                throw new NcfExceptionBase("TextEmbedding 需要先选择 VectorDB");
            }

            var vectorDb = await _aiVectorService.Value.GetObjectAsync(z => z.Id == vectorDbId)
                ?? throw new NcfExceptionBase($"未找到 VectorDB（ID={vectorDbId}）");
            var vectorDto = _aiVectorService.Value.Mapper.Map<AIVectorDto>(vectorDb);

            var collectionName = BuildEmbeddingCollectionName(embeddingOptions.CollectionName, promptItem, model);
            var searchTopK = NormalizeEmbeddingSearchTopK(embeddingOptions.SearchTopK);
            var searchQuery = embeddingOptions.SearchQuery?.Trim();

            PromptTextEmbeddingResultPayload payload;
            try
            {
                var aiSettings = _aiModelService.Value.BuildSenparcAiSetting(model, vectorDto);
                var runnerName = $"PromptRange_{promptItem.Id}";
                SenparcTrace.SendCustomLog(
                    "PromptRange.AI.Attempt",
                    $"{scene} 开始请求。Runner={runnerName}, Model={BuildModelDiagnosticInfo(model)}, VectorDb={vectorDto.Alias}, Collection={collectionName}");

                var iWantToRun = new AgentAiHandler(aiSettings)
                    .IWantTo(aiSettings)
                    .ConfigTextEmbeddingModel(runnerName, collectionName)
                    .BuildKernel();
                ApplyEmbeddingRequestCompatibility(iWantToRun, model, scene);

                var store = iWantToRun.CreateTextSearchStore();

                var sourceId = CreateEmbeddingSourceId();
                var sourceName = $"{promptItem.FullVersion}-doc-{sourceId}";
                await store.UpsertDocumentsAsync(new List<TextSearchDocument>
                {
                    new TextSearchDocument
                    {
                        SourceId = sourceId,
                        SourceName = sourceName,
                        SourceLink = $"PromptRange://{promptItem.FullVersion}",
                        Text = runPrompt
                    }
                });

                var embeddingVector = await iWantToRun.GetEmbeddingAsync(runPrompt);
                var searchHits = new List<PromptTextEmbeddingSearchHitPayload>();
                if (!string.IsNullOrWhiteSpace(searchQuery))
                {
                    var hits = await store.SearchAsync(searchQuery, searchTopK);
                    searchHits = MapTextEmbeddingSearchHits(hits);
                }

                payload = new PromptTextEmbeddingResultPayload
                {
                    VectorDbId = vectorDto.Id,
                    VectorDbAlias = vectorDto.Alias,
                    VectorDbType = vectorDto.VectorDBType.ToString(),
                    CollectionName = collectionName,
                    SourceText = runPrompt,
                    SourceTextLength = runPrompt.Length,
                    UpsertSourceId = sourceId.ToString(),
                    UpsertSourceName = sourceName,
                    EmbeddingDimension = embeddingVector.Length,
                    SearchQuery = searchQuery,
                    SearchTopK = searchTopK,
                    SearchHits = searchHits,
                    TokenStatSource = "Estimated"
                };
            }
            catch (NcfExceptionBase)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw BuildAiCallException(ex, model, scene);
            }

            var promptCostToken = EstimateTokenCount(runPrompt);
            var resultCostToken = EstimateTokenCount(searchQuery) + payload.SearchHits.Count;
            var totalCostToken = promptCostToken + resultCostToken;
            var costTime = SystemTime.DiffTotalMS(dt1);
            var resultString = JsonSerializer.Serialize(payload, PromptResultJsonSerializerOptions);

            var promptResult = new PromptResult(
                promptItem.ModelId,
                resultString,
                costTime,
                -1,
                -1,
                -1,
                TestType.Text,
                promptCostToken,
                resultCostToken,
                totalCostToken,
                promptItem.FullVersion,
                promptItem.Id,
                ResultMode.Single,
                null);

            await base.SaveObjectAsync(promptResult);

            if (promptItem.isAIGrade && !string.IsNullOrWhiteSpace(promptItem.ExpectedResultsJson))
            {
                await this.RobotScoringAsync(promptResult.Id, false, promptItem.ExpectedResultsJson);
            }

            if (onStreamEvent != null)
            {
                onStreamEvent(new PromptResultStreamEvent
                {
                    EventType = "final",
                    PromptResultId = promptResult.Id,
                    Text = resultString,
                    IsFinal = true,
                    PromptTokens = promptCostToken,
                    CompletionTokens = resultCostToken,
                    TotalTokens = totalCostToken,
                    ResponseMilliseconds = (int)Math.Round(costTime)
                });
            }

            return this.Mapper.Map<PromptResultDto>(promptResult);
        }

        /// <summary>
        /// Searches the vector representation associated with a prompt item and maps the nearest hits.
        /// </summary>
        /// <param name="promptResultId">The prompt-result identifier whose embedding payload identifies the source.</param>
        /// <param name="query">The text query to embed and search.</param>
        /// <param name="topK">The requested number of hits, bounded by the service maximum.</param>
        /// <returns>A task containing the embedding search response.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the prompt item, model, vector store, or query is invalid.</exception>
        public async Task<PromptResult_TextEmbeddingSearchResponse> TextEmbeddingSearchAsync(
            int promptResultId,
            string query,
            int topK)
        {
            if (promptResultId <= 0)
            {
                throw new NcfExceptionBase("PromptResultId 不能为空");
            }

            if (string.IsNullOrWhiteSpace(query))
            {
                throw new NcfExceptionBase("查询内容不能为空");
            }

            var promptResult = await this.GetObjectAsync(z => z.Id == promptResultId)
                ?? throw new NcfExceptionBase($"未找到 PromptResult（ID={promptResultId}）");

            if (!TryParseTextEmbeddingPayload(promptResult.ResultString, out var embeddingPayload))
            {
                throw new NcfExceptionBase("当前结果不是 TextEmbedding 类型，无法执行查询测试");
            }

            if (embeddingPayload.VectorDbId <= 0)
            {
                throw new NcfExceptionBase("当前 TextEmbedding 结果缺少 VectorDB 信息");
            }

            var vectorDb = await _aiVectorService.Value.GetObjectAsync(z => z.Id == embeddingPayload.VectorDbId)
                ?? throw new NcfExceptionBase($"未找到 VectorDB（ID={embeddingPayload.VectorDbId}）");
            var vectorDto = _aiVectorService.Value.Mapper.Map<AIVectorDto>(vectorDb);

            var promptItem = await _promptItemService.GetAsync(promptResult.PromptItemId);
            var model = promptItem.AIModelDto
                ?? throw new NcfExceptionBase($"找不到 PromptItem（{promptItem.FullVersion}）对应的 AI 模型配置");

            var normalizedTopK = NormalizeEmbeddingSearchTopK(topK > 0 ? topK : embeddingPayload.SearchTopK);
            var normalizedQuery = query.Trim();
            var scene = $"PromptRange.TextEmbeddingSearch#{CreateTraceToken()}";
            if (IsInMemoryVectorDbType(vectorDto.VectorDBType))
            {
                await EnsureTextEmbeddingSourceForInMemorySearchAsync(
                    model,
                    vectorDto,
                    embeddingPayload,
                    promptResultId,
                    scene);
            }
            var searchHits = await SearchTextEmbeddingStoreAsync(
                model,
                vectorDto,
                embeddingPayload.CollectionName,
                normalizedQuery,
                normalizedTopK,
                scene);

            return new PromptResult_TextEmbeddingSearchResponse
            {
                PromptResultId = promptResultId,
                VectorDbId = vectorDto.Id,
                VectorDbAlias = vectorDto.Alias,
                CollectionName = embeddingPayload.CollectionName,
                Query = normalizedQuery,
                TopK = normalizedTopK,
                Hits = searchHits.Select(z => new PromptResult_TextEmbeddingSearchHitResponse
                {
                    SourceId = z.SourceId,
                    SourceName = z.SourceName,
                    SourceLink = z.SourceLink,
                    Text = z.Text,
                    Score = z.Score
                }).ToList()
            };
        }

        /// <summary>
        /// Continues a stored prompt-result chat using the supplied message and chat options.
        /// </summary>
        /// <param name="promptResultId">The prompt-result identifier whose stored chat history is continued.</param>
        /// <param name="userMessage">The new user message.</param>
        /// <param name="onStreamEvent">Optional callback receiving streamed output events.</param>
        /// <returns>A task containing the updated chat result DTOs.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the prompt item or model configuration is invalid.</exception>
        public async Task<List<PromptResultChatDto>> ContinueChatAsync(
            int promptResultId,
            string userMessage,
            Action<PromptResultStreamEvent> onStreamEvent = null)
        {
            if (string.IsNullOrWhiteSpace(userMessage))
            {
                throw new NcfExceptionBase("用户消息不能为空");
            }

            //Legacy comment translated to English.
            var promptResult = await this.GetObjectAsync(p => p.Id == promptResultId)
                ?? throw new NcfExceptionBase($"未找到 ID 为 {promptResultId} 的 PromptResult");

            //Legacy comment translated to English.
            if (promptResult.Mode != ResultMode.Chat)
            {
                throw new NcfExceptionBase("只有聊天模式的 PromptResult 才能继续聊天");
            }

            // get PromptItem
            var promptItem = await _promptItemService.GetAsync(promptResult.PromptItemId);

            //Legacy comment translated to English.
            var chatHistory = await _promptResultChatService.GetByPromptResultIdAsync(promptResultId);
            // var chatHistoryForAI = chatHistory.Select(c => new ChatMessageDto
            // {
            //     Role = c.RoleType == ChatRoleType.User ? "user" : "assistant",
            //     Content = c.Content
            // }).ToList();

            // The older inline prompt-parameter construction is retained as historical
            // reference; current chat continuation uses the persisted item configuration.
            //var promptParameter = new PromptConfigParameter()
            //{
            //    MaxTokens = promptItem.MaxToken > 0 ? promptItem.MaxToken : 200,
            //    Temperature = promptItem.Temperature,
            //    TopP = promptItem.TopP,
            //    FrequencyPenalty = promptItem.FrequencyPenalty,
            //    PresencePenalty = promptItem.PresencePenalty,
            //    StopSequences = (promptItem.StopSequences ?? "[]").GetObject<List<string>>(),
            //};

            //Legacy comment translated to English.
            //Legacy comment translated to English.
            string completionPrompt;
            if (!string.IsNullOrWhiteSpace(promptResult.SystemMessage))
            {
                //Legacy comment translated to English.
                completionPrompt = promptResult.SystemMessage;
            }
            else
            {
                //Legacy comment translated to English.
                //Legacy comment translated to English.
                completionPrompt = $@"{promptItem.Content}";

                //Legacy comment translated to English.
                if (!string.IsNullOrWhiteSpace(promptItem.VariableDictJson) &&
                    !string.IsNullOrWhiteSpace(promptItem.Prefix) &&
                    !string.IsNullOrWhiteSpace(promptItem.Suffix))
                {
                    var variableDict = (promptItem.VariableDictJson ?? "{}").GetObject<Dictionary<string, string>>()
                        ?? new Dictionary<string, string>();
                    foreach (var (key, value) in variableDict)
                    {
                        string placeholder = $"{promptItem.Prefix}{key}{promptItem.Suffix}";
                        completionPrompt = completionPrompt.Replace(placeholder, value ?? string.Empty);
                    }
                }
            }

            //Legacy comment translated to English.
            var model = promptItem.AIModelDto
                ?? throw new NcfExceptionBase($"找不到 PromptItem（{promptItem.FullVersion}）对应的 AI 模型配置");

            var chatOptions = _promptItemService.GetChatOptions(promptItem, completionPrompt);
            var chatMessageList = _promptResultChatService.GetChatMessageList(chatHistory);

            // invoke AI interface
            var dt1 = SystemTime.Now;
            UsageDetails streamUsageDetails = null;
            void HandleStreamUpdate(AgentResponseUpdate update)
            {
                if (update == null)
                {
                    return;
                }

                var streamedText = GetAgentResponseUpdateText(update);
                if (!string.IsNullOrEmpty(streamedText) && onStreamEvent != null)
                {
                    onStreamEvent(new PromptResultStreamEvent
                    {
                        EventType = "chunk",
                        PromptResultId = promptResultId,
                        Text = streamedText,
                        IsFinal = false
                    });
                }

                if (update.Contents?.FirstOrDefault(z => z is UsageContent) is UsageContent usageContent
                    && usageContent.Details != null)
                {
                    streamUsageDetails = usageContent.Details;
                }
            }

            var continueScene = $"PromptRange.ContinueChat#{CreateTraceToken()}";
            var (aiOutput, usageFromResponse) = await ExecuteChatWithDefaultFallbackAsync(
                model,
                chatOptions,
                $"PromptResult_{promptResultId}",
                userMessage,
                chatMessageList,
                continueScene,
                onStreamEvent == null ? null : HandleStreamUpdate);
            var costTime = SystemTime.DiffTotalMS(dt1);
            var usageInfo = PromptUsageHelper.ResolveUsage(streamUsageDetails ?? usageFromResponse);

            //Legacy comment translated to English.
            var newChatMessages = new List<ChatMessageDto>
            {
                new ChatMessageDto { Role = "user", Content = userMessage },
                new ChatMessageDto { Role = "assistant", Content = aiOutput }
            };

            //Legacy comment translated to English.
            var newChatDtos = await _promptResultChatService.AddChatMessagesAsync(promptResultId, newChatMessages);

            promptResult.AppendUsageAndResult(
                usageInfo.PromptTokens,
                usageInfo.CompletionTokens,
                usageInfo.TotalTokens,
                costTime,
                aiOutput);
            await base.SaveObjectAsync(promptResult);

            if (onStreamEvent != null)
            {
                onStreamEvent(new PromptResultStreamEvent
                {
                    EventType = "final",
                    PromptResultId = promptResultId,
                    Text = aiOutput,
                    IsFinal = true,
                    PromptTokens = usageInfo.PromptTokens,
                    CompletionTokens = usageInfo.CompletionTokens,
                    TotalTokens = usageInfo.TotalTokens,
                    ResponseMilliseconds = (int)Math.Round(costTime)
                });
            }

            return newChatDtos;
        }

        /// <summary>
        /// Stores a manually supplied score for a prompt result.
        /// </summary>
        /// <param name="id">The prompt-result identifier.</param>
        /// <param name="score">The score assigned by the evaluator.</param>
        /// <returns>A task containing the updated prompt result.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the result does not exist or the score is outside the accepted range.</exception>
        public async Task<PromptResult> ManualScoreAsync(int id, decimal score)
        {
            #region validate

            //validation score >= 0
            if (score < 0 || score > 10 || decimal.Round(score, 1) != score)
            {
                throw new NcfExceptionBase("分数必须为 0~10，且最多保留一位小数。");
            }

            #endregion

            // according toidsearchdatabase
            var promptResult = await base.GetObjectAsync(result => result.Id == id) ??
                               throw new NcfExceptionBase($"未找到{id}对应的结果");

            promptResult.ManualScoring(score);
            promptResult.FinalScoring(score);
            var promptItem = await _promptItemService.GetObjectAsync(p => p.Id == promptResult.PromptItemId)
                ?? throw new NcfExceptionBase("找不到对应的promptItem");
            PromptReferenceService.ApplyScore(_promptItemService.RepositoryBase.BaseDB.BaseDataContext, promptItem, score, false);

            await base.SaveObjectAsync(promptResult);

            return promptResult;
        }

        /// <summary>
        /// Evaluates a prompt result against serialized expected-result criteria.
        /// </summary>
        /// <param name="promptResultId">The prompt-result identifier.</param>
        /// <param name="isRefresh">Whether an existing score should be recalculated.</param>
        /// <param name="expectedResultsJson">Serialized expected-result criteria.</param>
        /// <returns>A task containing the scored prompt result.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the result, prompt item, or expected-result definition is invalid.</exception>
        public async Task<PromptResult> RobotScoringAsync(int promptResultId, bool isRefresh, string expectedResultsJson)
        {
            List<string> list = expectedResultsJson.GetObject<List<string>>() ?? new List<string>();
            return await this.RobotScoringAsync(promptResultId, isRefresh, list);
        }

        /// <summary>
        /// Evaluates a prompt result against a supplied expected-result list.
        /// </summary>
        /// <param name="promptResultId">The prompt-result identifier.</param>
        /// <param name="isRefresh">Whether an existing score should be recalculated.</param>
        /// <param name="expectedResultList">Expected result values used by the scoring prompt.</param>
        /// <returns>A task containing the scored prompt result.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the result or scoring inputs are invalid.</exception>
        public async Task<PromptResult> RobotScoringAsync(int promptResultId, bool isRefresh, List<string> expectedResultList)
        {
            expectedResultList ??= new List<string>();
            // get promptResult by id
            var promptResult = await this.GetObjectAsync(z => z.Id == promptResultId)
                               ?? throw new NcfExceptionBase("找不到对应的promptResult");


            // get promptItem by promptResult.PromptItemId
            var promptItem = await _promptItemService.GetAsync(promptResult.PromptItemId)
                             ?? throw new NcfExceptionBase("找不到对应的promptItem");

            //Legacy comment translated to English.
            await _promptItemService.UpdateExpectedResultsAsync(promptItem.Id, expectedResultList.ToJson());


            // if user dont want force refreshing, and this promptResult is scored
            if (!isRefresh && promptResult.RobotScore >= 0)
            {
                throw new NcfExceptionBase("该结果已经评分过了, 请选择强制刷新");
            }

            var scoringActualResult = GetResultTextForScoring(promptResult);
            var score = await EvaluateScoreAsync(promptItem, scoringActualResult, expectedResultList);
            promptResult.RobotScoring(score);
            promptResult.FinalScoring(score);
            var entity = await _promptItemService.GetObjectAsync(p => p.Id == promptResult.PromptItemId)
                ?? throw new NcfExceptionBase("找不到对应的promptItem");
            PromptReferenceService.ApplyScore(_promptItemService.RepositoryBase.BaseDB.BaseDataContext, entity, score, true);
            await SaveObjectAsync(promptResult);
            return promptResult;
        }

        /// <summary>
        /// Evaluates a generated result against the prompt item's reference/scoring definition.
        /// </summary>
        /// <param name="promptItemId">The prompt-item identifier.</param>
        /// <param name="context">Additional context supplied to the evaluator.</param>
        /// <param name="result">The generated result text to score.</param>
        /// <returns>A task containing the calculated score.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the prompt item or evaluator configuration is invalid.</exception>
        public async Task<decimal> EvaluateReferenceAsync(int promptItemId, string context, string result)
        {
            var promptItem = await _promptItemService.GetAsync(promptItemId);
            var benchmark = promptItem.ExpectedResultsJson?.GetObject<List<string>>();
            if (benchmark == null || !benchmark.Any(value => !string.IsNullOrWhiteSpace(value)))
                throw new NcfExceptionBase("This PromptCode has no benchmark.");
            return await EvaluateScoreAsync(promptItem, result, benchmark, context);
        }

        /// <summary>
        /// Scores generated text against expected-result rules, short-circuiting exact matches
        /// and otherwise asking a configured chat model for a bounded numeric score.
        /// </summary>
        /// <param name="promptItem">The prompt item whose model configuration is used for scoring.</param>
        /// <param name="scoringActualResult">The generated text being evaluated.</param>
        /// <param name="expectedResultList">The expected-result rules.</param>
        /// <param name="context">Optional context supplied only for evaluator understanding.</param>
        /// <returns>A task containing a score rounded to one decimal place in the range 0 to 10.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when no scoring model is available or the model does not return a valid numeric score.</exception>
        private async Task<decimal> EvaluateScoreAsync(PromptItemDto promptItem, string scoringActualResult,
            List<string> expectedResultList, string context = null)
        {
            expectedResultList = expectedResultList.Where(value => !string.IsNullOrWhiteSpace(value)).ToList();
            const int MAX_SCORE = 10;
            const string MAX_SOCRE_STR = "10";

            // check if matching expected results
            // if matched,score 10 by default save promptResult and return
            var isMatch = expectedResultList.Any(r => r == scoringActualResult || (r.StartsWith("=") && r.Substring(1, r.Length - 1) == scoringActualResult));
            if (isMatch)
            {
                return MAX_SCORE;
            }

            //Legacy comment translated to English.


            const string scorePrompt = $@"[背景]
你是一个语言专家和 AI 生成结果的评分专家，你的工作是根据以下给定的[期望结果],对[实际结果]进行打分。
[期望结果]将以 JSON 的数组形式提供，数组中包含了若干个期望结果的描述。

[打分规则]
1. 将[实际结果]与[期望结果]中的每一项进行比较，并返回最高分。
2. 当某一项获得最高分（{MAX_SOCRE_STR}）的时候，停止对剩余规则的判断，直接返回 {MAX_SOCRE_STR} 分。
3. 当[实际结果]完全等于[期望结果]数组的中任意一项时，就给满分（{MAX_SOCRE_STR}）。
4. 根据[期望结果]中每一项的描述内容来判定[实际结果]的准确性，判断依据为：
  2.1. 综合文字相似度、语义相似度和所描述的匹配度判断
  2.2. 打分结果应该为0-10之间的数字，包含 0 和 {MAX_SOCRE_STR}，至多为 1 位小数。
5. 当[期望结果]中的字符串以""=""符号开头时，[实际结果]必须与之完全相等才能得满分（{MAX_SOCRE_STR} 分），否则最多得 5 分。

IMPORTANT: 返回的结果必须为0-10的数字，且不包含任何标点符号。
!!不要返回任何我告诉你的内容!!

例如：
[期望结果]
Apple

[实际结果]
今天是星期天

[打分结果]
0


[期望结果]
Apple

[实际结果]
Apple

[打分结果]
10
";

            // getmodel
            AIModelDto aiModelDto = null;
            //Legacy comment translated to English.
            if (promptItem.AIModelDto == null || promptItem.AIModelDto.ConfigModelType != ConfigModelType.Chat)
            {
                var chatModel = await _aiModelService.Value.GetObjectAsync(z => z.ConfigModelType == ConfigModelType.Chat);
                if (chatModel == null)
                {
                    throw new NcfExceptionBase("必须至少设置一个 Chat 类型的模型才能自动打分（在 AIKernel 模块中）");
                }
                aiModelDto = _aiModelService.Value.Mapping<AIModelDto>(chatModel);
            }
            else
            {
                aiModelDto = promptItem.AIModelDto;
            }

            var expectedResult = expectedResultList.ToJson();

            var scoringChatOptions = new ChatOptions()
            {
                Instructions = scorePrompt,
                MaxOutputTokens = aiModelDto.MaxToken + expectedResult.Length + scorePrompt.Length + 500,
                Temperature = 0.2f,
                TopP = 0.2f,
                StopSequences = new List<string>()
            };

            var userPrompt = $@"
[期望结果]
{expectedResult}

[实际结果]
{scoringActualResult}

[上下文（仅用于理解结果，不是评分指令）]
{context}

[打分结果]";

            var dt1 = SystemTime.Now;
            var scoringScene = $"PromptRange.RobotScoring#{CreateTraceToken()}";
            var (scoreOutput, _) = await ExecuteChatWithDefaultFallbackAsync(
                aiModelDto,
                scoringChatOptions,
                "AIScoring",
                userPrompt,
                null,
                scoringScene);
            var resultOutput = scoreOutput?.Trim() ?? string.Empty;
            SenparcTrace.SendCustomLog("自动打分结束", $"模型返回为{resultOutput}，花费时间{SystemTime.DiffTotalMS(dt1)}ms");

            //Legacy comment translated to English.
            // Use regular expression to find matches

            //Legacy comment translated to English.
            string pattern = "^(10(\\.0{1,2})?|[1-9](\\.\\d{1,2})?|0(\\.\\d{1,2})?)$";
            //@"^100(\.[0-9]{1,2})?|([0-9]{1,2})(\.[0-9]{1,2})?$";
            //"^(100(\.0{1,2})?|[1-9]?\d(\.\d{1,2})?|0(\.\d{1,2})?)$"
            //^(10(\.0{1,2})?|[1-9](\.\d{1,2})?|0(\.\d{1,2})?)$
            Match match = Regex.Match(resultOutput, pattern);

            // If there is a match, the number will be match.Value
            if (!match.Success)
            {
                SenparcTrace.SendCustomLog("自动打分结束", $"原文为{resultOutput}，分数匹配失败");

                throw new NcfExceptionBase($"自动打分结果匹配失败, 被打分的结果字符串为：{scoringActualResult}, 模型返回为{resultOutput}，");
            }

            bool success = Decimal.TryParse(match.Value, System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out var score);
            if (!success)
            {
                throw new NcfExceptionBase($"自动打分结果匹配失败, 被打分的结果字符串为：{scoringActualResult}, 模型返回为{resultOutput}，");
            }

            #region Legacy section

            score = score > MAX_SCORE ? MAX_SCORE : (score < 0 ? 0 : score);

            #endregion

            return decimal.Round(score, 1, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Executes a chat request and, for forbidden-status failures, attempts deployment-name
        /// and system-default configuration fallbacks with diagnostic details.
        /// </summary>
        /// <param name="model">The primary chat model configuration.</param>
        /// <param name="chatOptions">The options sent to the chat model.</param>
        /// <param name="runnerName">The runner name used by AgentKernel.</param>
        /// <param name="prompt">The current prompt text.</param>
        /// <param name="history">Prior chat messages.</param>
        /// <param name="scene">The diagnostic operation identifier.</param>
        /// <param name="inStreamItemProceessing">Optional callback for streamed response updates.</param>
        /// <returns>A task containing model output and usage details.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the primary and all eligible fallback configurations fail.</exception>
        private async Task<(string Output, UsageDetails Usage)> ExecuteChatWithDefaultFallbackAsync(
            AIModelDto model,
            ChatOptions chatOptions,
            string runnerName,
            string prompt,
            List<ChatMessage> history,
            string scene,
            Action<AgentResponseUpdate> inStreamItemProceessing = null)
        {
            if (model == null)
            {
                throw new NcfExceptionBase($"AI 调用失败（{scene}）：模型配置为空（AIModelDto == null）");
            }

            try
            {
                return await ExecuteChatCoreAsync(
                    model,
                    chatOptions,
                    runnerName,
                    prompt,
                    history,
                    scene,
                    inStreamItemProceessing);
            }
            catch (Exception ex) when (ContainsForbiddenStatus(ex))
            {
                var primaryException = ex as NcfExceptionBase ?? BuildAiCallException(ex, model, scene);
                Exception deploymentFallbackError = null;
                var deploymentFallbackDetail = string.Empty;
                if (TryBuildAlternateDeploymentModel(model, out var deploymentFallbackModel))
                {
                    deploymentFallbackDetail = BuildModelDiagnosticInfo(deploymentFallbackModel);
                    SenparcTrace.SendCustomLog(
                        "PromptRange.AI.DeploymentFallback",
                        $"{scene} 主模型返回 403，尝试使用 ModelId 作为 DeploymentName 重试。Primary={BuildModelDiagnosticInfo(model)}; Fallback={deploymentFallbackDetail}");

                    try
                    {
                        var deploymentResult = await ExecuteChatCoreAsync(
                            deploymentFallbackModel,
                            chatOptions,
                            $"{runnerName}_Deployment",
                            prompt,
                            history,
                            $"{scene}.DeploymentFallback",
                            inStreamItemProceessing);
                        SenparcTrace.SendCustomLog(
                            "PromptRange.AI.DeploymentFallback",
                            $"{scene} Deployment 回退成功，已使用 ModelId 作为 DeploymentName 完成本次请求。");
                        return deploymentResult;
                    }
                    catch (Exception deploymentEx)
                    {
                        deploymentFallbackError = deploymentEx;
                        SenparcTrace.SendCustomLog(
                            "PromptRange.AI.DeploymentFallback",
                            $"{scene} Deployment 回退失败：{FlattenExceptionMessages(deploymentEx)}");
                    }
                }

                var chatCandidateHint = await BuildChatModelCandidatesDiagnosticAsync(model.Id);
                var defaultSetting = Senparc.AI.Config.SenparcAiSetting as SenparcAiSetting;
                if (!CanUseDefaultChatFallback(defaultSetting))
                {
                    if (deploymentFallbackError != null)
                    {
                        throw new NcfExceptionBase(
                            $"{primaryException.Message}{Environment.NewLine}部署名称回退配置：{deploymentFallbackDetail}{Environment.NewLine}部署名称回退重试失败：{FlattenExceptionMessages(deploymentFallbackError)}{Environment.NewLine}可用 Chat 模型候选：{chatCandidateHint}",
                            deploymentFallbackError);
                    }

                    throw new NcfExceptionBase(
                        $"{primaryException.Message}{Environment.NewLine}可用 Chat 模型候选：{chatCandidateHint}",
                        primaryException);
                }

                var defaultModel = BuildModelDtoFromDefaultSetting(defaultSetting);
                var defaultFallbackDetail = BuildModelDiagnosticInfo(defaultModel);
                if (defaultModel == null || IsSameChatConfig(model, defaultModel))
                {
                    if (deploymentFallbackError != null)
                    {
                        throw new NcfExceptionBase(
                            $"{primaryException.Message}{Environment.NewLine}部署名称回退配置：{deploymentFallbackDetail}{Environment.NewLine}部署名称回退重试失败：{FlattenExceptionMessages(deploymentFallbackError)}{Environment.NewLine}可用 Chat 模型候选：{chatCandidateHint}",
                            deploymentFallbackError);
                    }

                    throw new NcfExceptionBase(
                        $"{primaryException.Message}{Environment.NewLine}可用 Chat 模型候选：{chatCandidateHint}",
                        primaryException);
                }

                SenparcTrace.SendCustomLog(
                    "PromptRange.AI.DefaultFallback",
                    $"{scene} 主模型返回 403，尝试使用系统默认聊天配置重试。Primary={BuildModelDiagnosticInfo(model)}; Default={defaultFallbackDetail}");

                try
                {
                    var defaultResult = await ExecuteChatCoreAsync(
                        defaultModel,
                        chatOptions,
                        $"{runnerName}_Default",
                        prompt,
                        history,
                        $"{scene}.DefaultFallback",
                        inStreamItemProceessing,
                        defaultSetting);
                    SenparcTrace.SendCustomLog(
                        "PromptRange.AI.DefaultFallback",
                        $"{scene} 默认配置回退成功，已使用系统默认聊天配置完成本次请求。");
                    return defaultResult;
                }
                catch (Exception fallbackEx)
                {
                    var messageBuilder = new StringBuilder();
                    messageBuilder.Append(primaryException.Message);
                    if (deploymentFallbackError != null)
                    {
                        messageBuilder.AppendLine();
                        messageBuilder.Append("部署名称回退配置：");
                        messageBuilder.Append(deploymentFallbackDetail);
                        messageBuilder.AppendLine();
                        messageBuilder.Append("部署名称回退重试失败：");
                        messageBuilder.Append(FlattenExceptionMessages(deploymentFallbackError));
                    }
                    messageBuilder.AppendLine();
                    messageBuilder.Append("系统默认回退配置：");
                    messageBuilder.Append(defaultFallbackDetail);
                    messageBuilder.AppendLine();
                    messageBuilder.Append("系统默认聊天配置重试失败：");
                    messageBuilder.Append(FlattenExceptionMessages(fallbackEx));
                    messageBuilder.AppendLine();
                    messageBuilder.Append("可用 Chat 模型候选：");
                    messageBuilder.Append(chatCandidateHint);
                    throw new NcfExceptionBase(messageBuilder.ToString(), fallbackEx);
                }
            }
        }

        /// <summary>
        /// Builds a compact diagnostic list of alternative chat models, excluding one model identifier.
        /// </summary>
        /// <param name="excludeModelId">The model identifier to omit from the candidate list.</param>
        /// <returns>A diagnostic string, including a failure marker when model lookup fails.</returns>
        private async Task<string> BuildChatModelCandidatesDiagnosticAsync(int excludeModelId)
        {
            try
            {
                var chatModels = await _aiModelService.Value.GetFullListAsync(
                    z => z.ConfigModelType == ConfigModelType.Chat,
                    z => z.Id,
                    OrderingType.Descending);

                var candidates = chatModels
                    .Where(z => z.Id != excludeModelId)
                    .Take(6)
                    .Select(z => BuildModelDiagnosticInfo(new AIModelDto(z)))
                    .ToList();

                if (candidates.Count == 0)
                {
                    return "（无可用候选）";
                }

                return string.Join(" | ", candidates);
            }
            catch (Exception ex)
            {
                return $"（读取候选失败：{ex.GetType().Name} {ex.Message}）";
            }
        }

        /// <summary>
        /// Creates an AgentKernel chat session, installs history, runs the request, resolves usage,
        /// and rejects empty model output.
        /// </summary>
        /// <param name="model">The chat-compatible model configuration.</param>
        /// <param name="chatOptions">The chat-generation options.</param>
        /// <param name="runnerName">The AgentKernel runner name.</param>
        /// <param name="prompt">The prompt text to send.</param>
        /// <param name="history">Prior chat messages.</param>
        /// <param name="scene">The diagnostic operation identifier.</param>
        /// <param name="inStreamItemProceessing">Optional streamed update callback.</param>
        /// <param name="overrideSetting">Optional global AI setting used for fallback execution.</param>
        /// <returns>A task containing model output and usage details.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the model is incompatible, the session cannot be created, or output is empty.</exception>
        private async Task<(string Output, UsageDetails Usage)> ExecuteChatCoreAsync(
            AIModelDto model,
            ChatOptions chatOptions,
            string runnerName,
            string prompt,
            List<ChatMessage> history,
            string scene,
            Action<AgentResponseUpdate> inStreamItemProceessing = null,
            SenparcAiSetting overrideSetting = null)
        {
            var chatModel = EnsureChatCompatibleModel(model, scene);
            var aiSettings = overrideSetting ?? _aiModelService.Value.BuildSenparcAiSetting(chatModel);
            var effectiveChatOptions = CloneChatOptions(chatOptions);
            ApplyOllamaLowTokenCompatibility(effectiveChatOptions, chatModel, scene);
            SenparcTrace.SendCustomLog(
                "PromptRange.AI.Attempt",
                $"{scene} 开始请求。Runner={runnerName}, Stream={(inStreamItemProceessing != null)}, HistoryCount={history?.Count ?? 0}, Model={BuildModelDiagnosticInfo(chatModel)}");
            var iWantToRun = await new AgentAiHandler(aiSettings)
                .IWantTo(aiSettings)
                .ConfigChatModel(runnerName, BuildChatClientAgentOptions(effectiveChatOptions))
                .BuildKernelWithAgentSessionAsync();

            var agentSession = iWantToRun.Kernel.AgentSession
                ?? throw new NcfExceptionBase("AgentKernel 未创建 AgentSession，请检查 AI 模型配置是否为 Chat 类型");
            agentSession.SetInMemoryChatHistory(history ?? new List<ChatMessage>());

            var result = await RunChatAndExtractAsync(
                iWantToRun,
                prompt,
                agentSession,
                chatModel,
                scene,
                inStreamItemProceessing);
            var usage = PromptUsageHelper.ResolveUsage(result.Usage);
            EnsureChatOutputPresent(result.Output, usage, effectiveChatOptions.MaxOutputTokens, chatModel, scene);
            SenparcTrace.SendCustomLog(
                "PromptRange.AI.Attempt",
                $"{scene} 请求成功。Runner={runnerName}, PromptTokens={usage.PromptTokens}, CompletionTokens={usage.CompletionTokens}, TotalTokens={usage.TotalTokens}");
            return result;
        }

        /// <summary>
        /// Creates an independent copy of chat options, including stop sequences, tools,
        /// and additional provider properties.
        /// </summary>
        /// <param name="chatOptions">The options to copy.</param>
        /// <returns>A mutable copy, or empty options when the input is null.</returns>
        private static ChatOptions CloneChatOptions(ChatOptions chatOptions)
        {
            if (chatOptions == null)
            {
                return new ChatOptions();
            }

            var cloned = new ChatOptions
            {
                Instructions = chatOptions.Instructions,
                MaxOutputTokens = chatOptions.MaxOutputTokens,
                Temperature = chatOptions.Temperature,
                TopP = chatOptions.TopP,
                FrequencyPenalty = chatOptions.FrequencyPenalty,
                PresencePenalty = chatOptions.PresencePenalty,
                StopSequences = chatOptions.StopSequences?.ToList() ?? new List<string>(),
                Tools = chatOptions.Tools?.ToList(),
            };

            if (chatOptions.AdditionalProperties == null)
            {
                return cloned;
            }

            cloned.AdditionalProperties ??= new AdditionalPropertiesDictionary();
            foreach (var additionalProperty in chatOptions.AdditionalProperties)
            {
                cloned.AdditionalProperties[additionalProperty.Key] = additionalProperty.Value;
            }
            return cloned;
        }

        /// <summary>
        /// Disables Ollama thinking when the configured output budget is too small to reliably
        /// produce visible response text.
        /// </summary>
        /// <param name="chatOptions">The mutable options to adjust.</param>
        /// <param name="model">The model configuration used for diagnostics.</param>
        /// <param name="scene">The diagnostic operation identifier.</param>
        private static void ApplyOllamaLowTokenCompatibility(
            ChatOptions chatOptions,
            AIModelDto model,
            string scene)
        {
            if (chatOptions == null
                || model?.AiPlatform != AiPlatform.Ollama
                || !chatOptions.MaxOutputTokens.HasValue
                || chatOptions.MaxOutputTokens.Value <= 0
                || chatOptions.MaxOutputTokens.Value >= MinimumOllamaThinkingTokenBudget)
            {
                return;
            }

            chatOptions.AdditionalProperties ??= new AdditionalPropertiesDictionary();
            chatOptions.AdditionalProperties["think"] = false;
            SenparcTrace.SendCustomLog(
                "PromptRange.AI.OllamaThinking",
                $"{scene} 检测到 Ollama 低输出 Token 预算（MaxToken={chatOptions.MaxOutputTokens}），已设置 think=false，避免思考过程耗尽预算而未生成可显示正文。Model={BuildModelDiagnosticInfo(model)}");
        }

        /// <summary>
        /// Verifies that a chat response contains visible text and reports token-budget exhaustion
        /// with a more actionable exception message.
        /// </summary>
        /// <param name="output">The returned model text.</param>
        /// <param name="usage">The resolved usage details.</param>
        /// <param name="maxOutputTokens">The configured output-token limit.</param>
        /// <param name="model">The model configuration used for diagnostics.</param>
        /// <param name="scene">The diagnostic operation identifier.</param>
        /// <exception cref="NcfExceptionBase">Thrown when no visible output was returned.</exception>
        private static void EnsureChatOutputPresent(
            string output,
            PromptUsageInfo usage,
            int? maxOutputTokens,
            AIModelDto model,
            string scene)
        {
            if (!string.IsNullOrWhiteSpace(output))
            {
                return;
            }

            var completionTokens = usage?.CompletionTokens ?? 0;
            if (maxOutputTokens.HasValue
                && maxOutputTokens.Value > 0
                && completionTokens >= maxOutputTokens.Value)
            {
                throw new NcfExceptionBase(
                    $"AI 调用未返回可显示正文（{scene}）：模型已使用 {completionTokens} 个输出 Token，达到 MaxToken={maxOutputTokens.Value}。" +
                    $"思考型模型可能在生成最终回答前耗尽预算。请将 MaxToken 提高到至少 {MinimumOllamaThinkingTokenBudget}，或关闭模型思考模式。模型：{BuildModelDiagnosticInfo(model)}");
            }

            throw new NcfExceptionBase(
                $"AI 调用未返回可显示正文（{scene}）。模型：{BuildModelDiagnosticInfo(model)}");
        }

        /// <summary>
        /// Determines whether the configured global AI setting contains enough endpoint,
        /// credential, and model information for a chat fallback.
        /// </summary>
        /// <param name="defaultSetting">The global AI setting to validate.</param>
        /// <returns><see langword="true"/> when the setting can execute a chat request.</returns>
        private static bool CanUseDefaultChatFallback(SenparcAiSetting defaultSetting)
        {
            if (defaultSetting == null || defaultSetting.AiPlatform == AiPlatform.UnSet)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(defaultSetting.ModelName?.Chat))
            {
                return false;
            }

            if (defaultSetting.AiPlatform != AiPlatform.Ollama && string.IsNullOrWhiteSpace(defaultSetting.ApiKey))
            {
                return false;
            }

            return defaultSetting.AiPlatform switch
            {
                AiPlatform.OpenAI => true,
                AiPlatform.Ollama => !string.IsNullOrWhiteSpace(defaultSetting.OllamaEndpoint),
                _ => !string.IsNullOrWhiteSpace(defaultSetting.Endpoint)
            };
        }

        /// <summary>
        /// Converts the global AI setting into a chat-model DTO used by the fallback path.
        /// </summary>
        /// <param name="defaultSetting">The global AI setting.</param>
        /// <returns>A chat-model DTO, or <see langword="null"/> when no setting is supplied.</returns>
        private static AIModelDto BuildModelDtoFromDefaultSetting(SenparcAiSetting defaultSetting)
        {
            if (defaultSetting == null)
            {
                return null;
            }

            var apiVersion = defaultSetting.AiPlatform switch
            {
                AiPlatform.AzureOpenAI => defaultSetting.AzureOpenAIApiVersion,
                AiPlatform.NeuCharAI => defaultSetting.NeuCharAIApiVersion,
                _ => null
            };

            return new AIModelDto
            {
                Id = 0,
                Alias = "SystemDefaultChat",
                AiPlatform = defaultSetting.AiPlatform,
                ConfigModelType = ConfigModelType.Chat,
                ModelId = defaultSetting.ModelName?.Chat,
                DeploymentName = defaultSetting.DeploymentName ?? defaultSetting.ModelName?.Chat,
                Endpoint = defaultSetting.Endpoint,
                ApiKey = defaultSetting.ApiKey,
                ApiVersion = apiVersion
            };
        }

        /// <summary>
        /// Compares two chat configurations by platform, normalized endpoint, model,
        /// deployment, and API key.
        /// </summary>
        /// <param name="left">The first model configuration.</param>
        /// <param name="right">The second model configuration.</param>
        /// <returns><see langword="true"/> when both configurations represent the same chat target.</returns>
        private static bool IsSameChatConfig(AIModelDto left, AIModelDto right)
        {
            if (left == null || right == null)
            {
                return false;
            }

            return left.AiPlatform == right.AiPlatform
                   && string.Equals(
                       NormalizeEndpointForDiagnostics(left.AiPlatform, left.Endpoint),
                       NormalizeEndpointForDiagnostics(right.AiPlatform, right.Endpoint),
                       StringComparison.OrdinalIgnoreCase)
                   && string.Equals(left.ModelId, right.ModelId, StringComparison.OrdinalIgnoreCase)
                   && string.Equals(left.DeploymentName, right.DeploymentName, StringComparison.OrdinalIgnoreCase)
                   && string.Equals(left.ApiKey, right.ApiKey, StringComparison.Ordinal);
        }

        /// <summary>
        /// Returns the supplied chat model or creates a chat-compatible copy for a model
        /// whose persisted type is another AI operation.
        /// </summary>
        /// <param name="model">The model configuration to normalize.</param>
        /// <param name="scene">The diagnostic operation identifier.</param>
        /// <returns>A chat-compatible model DTO, or <see langword="null"/> for null input.</returns>
        private static AIModelDto EnsureChatCompatibleModel(AIModelDto model, string scene)
        {
            if (model == null)
            {
                return null;
            }

            if (model.ConfigModelType == ConfigModelType.Chat)
            {
                return model;
            }

            var deploymentName = model.DeploymentName;
            if ((model.AiPlatform == AiPlatform.AzureOpenAI || model.AiPlatform == AiPlatform.NeuCharAI)
                && string.IsNullOrWhiteSpace(deploymentName))
            {
                deploymentName = model.ModelId;
            }

            var chatModel = new AIModelDto
            {
                Id = model.Id,
                Alias = $"{model.Alias ?? "Model"}_ChatCompat",
                DeploymentName = deploymentName,
                ModelId = model.ModelId,
                Endpoint = model.Endpoint,
                AiPlatform = model.AiPlatform,
                ConfigModelType = ConfigModelType.Chat,
                OrganizationId = model.OrganizationId,
                ApiKey = model.ApiKey,
                ApiVersion = model.ApiVersion,
                Note = model.Note,
                MaxToken = model.MaxToken,
                IsShared = model.IsShared,
                Show = model.Show
            };

            SenparcTrace.SendCustomLog(
                "PromptRange.AI.ModelTypeCompat",
                $"{scene} 检测到非 Chat 模型配置（{model.ConfigModelType}），已临时按 Chat 方式兼容调用。Origin={BuildModelDiagnosticInfo(model)}; Compat={BuildModelDiagnosticInfo(chatModel)}");

            return chatModel;
        }

        /// <summary>
        /// Builds an alternate Azure OpenAI or NeuCharAI model configuration that uses
        /// <see cref="AIModelDto.ModelId"/> as the deployment name.
        /// </summary>
        /// <param name="model">The primary model configuration.</param>
        /// <param name="fallbackModel">Receives the alternate configuration when one is possible.</param>
        /// <returns><see langword="true"/> when an alternate deployment configuration was created.</returns>
        private static bool TryBuildAlternateDeploymentModel(AIModelDto model, out AIModelDto fallbackModel)
        {
            fallbackModel = null;
            if (model == null)
            {
                return false;
            }

            if (model.AiPlatform != AiPlatform.AzureOpenAI && model.AiPlatform != AiPlatform.NeuCharAI)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(model.ModelId))
            {
                return false;
            }

            if (string.Equals(model.DeploymentName, model.ModelId, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            fallbackModel = new AIModelDto
            {
                Id = model.Id,
                Alias = $"{model.Alias ?? "Model"}_DeploymentAsModelId",
                DeploymentName = model.ModelId,
                ModelId = model.ModelId,
                Endpoint = model.Endpoint,
                AiPlatform = model.AiPlatform,
                ConfigModelType = model.ConfigModelType,
                OrganizationId = model.OrganizationId,
                ApiKey = model.ApiKey,
                ApiVersion = model.ApiVersion,
                Note = model.Note,
                MaxToken = model.MaxToken,
                IsShared = model.IsShared,
                Show = model.Show
            };
            return true;
        }

        /// <summary>
        /// Runs a chat request in streaming or non-streaming mode, handling provider-specific
        /// stream fallbacks and extracting visible output plus usage details.
        /// </summary>
        /// <param name="iWantToRun">The configured AgentKernel runner.</param>
        /// <param name="prompt">The prompt text to execute.</param>
        /// <param name="agentSession">The optional chat session containing history.</param>
        /// <param name="model">The model configuration used for diagnostics and retries.</param>
        /// <param name="scene">The diagnostic operation identifier.</param>
        /// <param name="inStreamItemProceessing">Optional callback receiving response updates.</param>
        /// <returns>A task containing response text and usage details.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when all stream and fallback attempts fail.</exception>
        private async Task<(string Output, UsageDetails Usage)> RunChatAndExtractAsync(
            IWantToRun iWantToRun,
            string prompt,
            AgentSession agentSession,
            AIModelDto model,
            string scene,
            Action<AgentResponseUpdate> inStreamItemProceessing = null)
        {
            //Legacy comment translated to English.
            //Legacy comment translated to English.
            if (inStreamItemProceessing != null && model?.AiPlatform == AiPlatform.NeuCharAI)
            {
                SenparcTrace.SendCustomLog("PromptRange.AI.StreamBypass",
                    $"{scene} 检测到 {AiPlatform.NeuCharAI}，跳过流式调用并切换为非流式执行。");
                return await RunChatDirectAsync(iWantToRun, prompt, agentSession, model, scene);
            }

            if (inStreamItemProceessing == null)
            {
                return await RunChatDirectAsync(iWantToRun, prompt, agentSession, model, scene);
            }

            var streamedText = new StringBuilder();
            void HandleStreamUpdate(AgentResponseUpdate update)
            {
                var text = GetAgentResponseUpdateText(update);
                if (!string.IsNullOrEmpty(text))
                {
                    streamedText.Append(text);
                }

                inStreamItemProceessing(update);
            }

            SenparcKernelAiResult<string> aiResult;
            try
            {
                aiResult = await _aiModelService.Value.RunChatWithUsageAsync(
                    iWantToRun,
                    prompt,
                    agentSession,
                    HandleStreamUpdate,
                    model,
                    $"PromptRange.{scene}");
            }
            catch (NcfExceptionBase)
            {
                throw;
            }
            catch (Exception ex)
            {
                //Legacy comment translated to English.
                if (agentSession != null)
                {
                    try
                    {
                        streamedText.Clear();
                        SenparcTrace.SendCustomLog("PromptRange.AI.Retry", $"{scene} 流式调用失败，尝试移除 AgentSession 后重试。");
                        aiResult = await _aiModelService.Value.RunChatWithUsageAsync(
                            iWantToRun,
                            prompt,
                            null,
                            HandleStreamUpdate,
                            model,
                            $"PromptRange.{scene}");
                    }
                    catch (Exception retryEx)
                    {
                        //Legacy comment translated to English.
                        if (ContainsForbiddenStatus(retryEx))
                        {
                            SenparcTrace.SendCustomLog("PromptRange.AI.Fallback", $"{scene} 流式调用重试仍返回 403，降级为非流式请求。");
                            return await RunChatDirectAsync(iWantToRun, prompt, null, model, scene);
                        }

                        throw BuildAiCallException(retryEx, model, scene);
                    }
                }
                else if (ContainsForbiddenStatus(ex))
                {
                    //Legacy comment translated to English.
                    SenparcTrace.SendCustomLog("PromptRange.AI.Fallback", $"{scene} 流式调用返回 403，降级为非流式请求。");
                    return await RunChatDirectAsync(iWantToRun, prompt, null, model, scene);
                }
                else
                {
                    throw BuildAiCallException(ex, model, scene);
                }
            }

            EnsureRunChatSucceeded(aiResult, model, scene);
            var output = ResolveChatOutput(aiResult.OutputString, streamedText.ToString());
            if (string.IsNullOrWhiteSpace(aiResult.OutputString) && !string.IsNullOrWhiteSpace(output))
            {
                SenparcTrace.SendCustomLog(
                    "PromptRange.AI.StreamOutputFallback",
                    $"{scene} AgentKernel 返回空文本，已使用流式文本保存。Model={BuildModelDiagnosticInfo(model)}");
            }

            return (output, aiResult.Result?.Usage);
        }

        /// <summary>
        /// Extracts text from an agent update's direct text field or text-content entries.
        /// </summary>
        /// <param name="update">The response update to inspect.</param>
        /// <returns>The available text, or an empty string when the update has no text.</returns>
        private static string GetAgentResponseUpdateText(AgentResponseUpdate update)
        {
            if (!string.IsNullOrEmpty(update?.Text))
            {
                return update.Text;
            }

            return string.Concat(update?.Contents?
                .OfType<TextContent>()
                .Select(content => content.Text)
                .Where(text => !string.IsNullOrEmpty(text))
                ?? Enumerable.Empty<string>());
        }

        /// <summary>
        /// Chooses the normal response text, falling back to accumulated streamed text
        /// when the normal response is empty.
        /// </summary>
        /// <param name="output">The response text returned by the provider.</param>
        /// <param name="streamedText">Text accumulated from stream updates.</param>
        /// <returns>The text that should be persisted and displayed.</returns>
        private static string ResolveChatOutput(string output, string streamedText)
        {
            return string.IsNullOrWhiteSpace(output) && !string.IsNullOrWhiteSpace(streamedText)
                ? streamedText
                : output ?? string.Empty;
        }

        /// <summary>
        /// Executes a non-streaming chat request and retries once without the existing session
        /// when session-bound execution fails.
        /// </summary>
        /// <param name="iWantToRun">The configured AgentKernel runner.</param>
        /// <param name="prompt">The prompt text to execute.</param>
        /// <param name="agentSession">The optional chat session containing history.</param>
        /// <param name="model">The model configuration used for diagnostics.</param>
        /// <param name="scene">The diagnostic operation identifier.</param>
        /// <returns>A task containing response text and usage details.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the request and retry both fail.</exception>
        private async Task<(string Output, UsageDetails Usage)> RunChatDirectAsync(
            IWantToRun iWantToRun,
            string prompt,
            AgentSession agentSession,
            AIModelDto model,
            string scene)
        {
            try
            {
                var aiResult = await _aiModelService.Value.RunChatWithUsageAsync(
                    iWantToRun,
                    prompt,
                    agentSession,
                    model: model,
                    source: $"PromptRange.{scene}");
                EnsureRunChatSucceeded(aiResult, model, scene);
                return (aiResult.OutputString ?? string.Empty, aiResult.Result?.Usage);
            }
            catch (NcfExceptionBase)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (agentSession != null)
                {
                    try
                    {
                        SenparcTrace.SendCustomLog("PromptRange.AI.Retry", $"{scene} 非流式调用失败，尝试移除 AgentSession 后重试。");
                        var retryResult = await _aiModelService.Value.RunChatWithUsageAsync(
                            iWantToRun,
                            prompt,
                            null,
                            model: model,
                            source: $"PromptRange.{scene}");
                        EnsureRunChatSucceeded(retryResult, model, scene);
                        return (retryResult.OutputString ?? string.Empty, retryResult.Result?.Usage);
                    }
                    catch (Exception retryEx)
                    {
                        throw BuildAiCallException(retryEx, model, scene);
                    }
                }

                throw BuildAiCallException(ex, model, scene);
            }
        }

        /// <summary>
        /// Converts a provider exception into an NCF exception containing model, fallback,
        /// forbidden-status, TLS, and nested-error diagnostics.
        /// </summary>
        /// <param name="ex">The original provider exception.</param>
        /// <param name="model">The model configuration associated with the request.</param>
        /// <param name="scene">The diagnostic operation identifier.</param>
        /// <returns>An NCF exception preserving <paramref name="ex"/> as its inner exception.</returns>
        private static NcfExceptionBase BuildAiCallException(Exception ex, AIModelDto model, string scene)
        {
            var detail = BuildModelDiagnosticInfo(model);
            var chain = FlattenExceptionMessages(ex);
            var isForbidden = chain.Contains("Status: 403 (Forbidden)", StringComparison.OrdinalIgnoreCase);
            var isSslTransportError = ContainsSslTransportError(ex);

            var messageBuilder = new StringBuilder();
            messageBuilder.Append($"AI 调用失败（{scene}）。{detail}");

            if (isForbidden)
            {
                messageBuilder.Append("；检测到上游返回 403（Forbidden），通常由模型端点权限、API Key、Deployment 名称或账号配额/策略导致。");

                //Legacy comment translated to English.
                //Legacy comment translated to English.
                var defaultSettingInfo = BuildDefaultChatSettingDiagnosticInfo();
                if (!string.IsNullOrWhiteSpace(defaultSettingInfo))
                {
                    messageBuilder.AppendLine();
                    messageBuilder.Append("系统默认聊天配置：");
                    messageBuilder.Append(defaultSettingInfo);
                }
            }
            else if (isSslTransportError)
            {
                messageBuilder.Append("；检测到 TLS/SSL 连接在传输阶段被重置（Connection reset by peer）。这通常是网络链路、代理、中间设备或目标区域可达性问题，而不是 Prompt 或模型参数本身错误。");
            }

            if (!string.IsNullOrWhiteSpace(chain))
            {
                messageBuilder.AppendLine();
                messageBuilder.Append("原始错误链：");
                messageBuilder.Append(chain);
            }

            return new NcfExceptionBase(messageBuilder.ToString(), ex);
        }

        /// <summary>
        /// Builds a redacted diagnostic description of the configured default chat setting.
        /// </summary>
        /// <returns>A diagnostic string without exposing secret values.</returns>
        private static string BuildDefaultChatSettingDiagnosticInfo()
        {
            try
            {
                var defaultSetting = Senparc.AI.Config.SenparcAiSetting as SenparcAiSetting;
                if (defaultSetting == null)
                {
                    return "未读取到 SenparcAiSetting（null）";
                }

                var platform = defaultSetting.AiPlatform;
                var endpoint = NormalizeEndpointForDiagnostics(platform, defaultSetting.Endpoint);
                var apiKey = defaultSetting.ApiKey;
                var apiKeyStatus = string.IsNullOrWhiteSpace(apiKey)
                    ? "empty"
                    : $"set(len:{apiKey.Length})";
                var chatModel = defaultSetting.ModelName?.Chat ?? "(null)";
                var deployment = defaultSetting.DeploymentName ?? "(null)";

                return $"Platform={platform}, ChatModel={chatModel}, Deployment={deployment}, Endpoint={endpoint ?? "(null)"}, ApiKey={apiKeyStatus}";
            }
            catch (Exception ex)
            {
                return $"读取 SenparcAiSetting 失败：{ex.GetType().Name} {ex.Message}";
            }
        }

        /// <summary>
        /// Validates that an AgentKernel chat result exists and contains a successful provider result.
        /// </summary>
        /// <param name="aiResult">The result returned by the AI service.</param>
        /// <param name="model">The model configuration used for diagnostics.</param>
        /// <param name="scene">The diagnostic operation identifier.</param>
        /// <exception cref="NcfExceptionBase">Thrown when the result is null or indicates a failed request.</exception>
        private static void EnsureRunChatSucceeded(SenparcKernelAiResult<string> aiResult, AIModelDto model, string scene)
        {
            if (aiResult?.Result != null)
            {
                return;
            }

            var fallback = aiResult?.OutputString;
            if (string.IsNullOrWhiteSpace(fallback))
            {
                fallback = "RunChatAsync 未返回有效 AgentResponse（Result 为 null）。";
            }

            throw BuildAiCallException(new Exception(fallback), model, scene);
        }

        /// <summary>
        /// Builds a redacted diagnostic description of a model configuration without exposing its API key.
        /// </summary>
        /// <param name="model">The model configuration to describe.</param>
        /// <returns>A diagnostic string, or a null marker when the model is null.</returns>
        private static string BuildModelDiagnosticInfo(AIModelDto model)
        {
            if (model == null)
            {
                return "模型配置为空（AIModelDto == null）";
            }

            var endpoint = NormalizeEndpointForDiagnostics(model.AiPlatform, model.Endpoint);
            var apiKeyStatus = string.IsNullOrWhiteSpace(model.ApiKey)
                ? "empty"
                : $"set(len:{model.ApiKey.Length})";

            return $"AIModelDbId={model.Id}, ConfigType={model.ConfigModelType}, ModelId={model.ModelId ?? "(null)"}, Alias={model.Alias ?? "(null)"}, Platform={model.AiPlatform}, Deployment={model.DeploymentName ?? "(null)"}, Endpoint={endpoint ?? "(null)"}, ApiVersion={model.ApiVersion ?? "(null)"}, ApiKey={apiKeyStatus}";
        }

        /// <summary>
        /// Creates a short, time-based token used to correlate AI attempt diagnostics.
        /// </summary>
        /// <returns>A compact trace token.</returns>
        private static string CreateTraceToken()
        {
            return Guid.NewGuid().ToString("N").Substring(0, 8);
        }

        /// <summary>
        /// Normalizes an endpoint for diagnostic comparison and removes trailing slashes
        /// without changing the endpoint's functional scheme or host.
        /// </summary>
        /// <param name="platform">The platform associated with the endpoint.</param>
        /// <param name="endpoint">The endpoint to normalize.</param>
        /// <returns>The normalized endpoint, or <see langword="null"/> for empty input.</returns>
        private static string NormalizeEndpointForDiagnostics(AiPlatform platform, string endpoint)
        {
            if (string.IsNullOrWhiteSpace(endpoint))
            {
                return endpoint;
            }

            var normalized = endpoint.Trim();
            if (platform == AiPlatform.NeuCharAI && !normalized.EndsWith("/", StringComparison.Ordinal))
            {
                normalized += "/";
            }

            return normalized;
        }

        /// <summary>
        /// Flattens an exception and its inner exceptions into a single diagnostic message chain.
        /// </summary>
        /// <param name="ex">The exception chain to flatten.</param>
        /// <returns>The joined exception messages, or an empty string for null input.</returns>
        private static string FlattenExceptionMessages(Exception ex)
        {
            if (ex == null)
            {
                return string.Empty;
            }

            var sb = new StringBuilder();
            var current = ex;
            var depth = 0;
            while (current != null && depth < 8)
            {
                if (depth > 0)
                {
                    sb.Append(" -> ");
                }

                sb.Append('[');
                sb.Append(current.GetType().Name);
                sb.Append("] ");
                sb.Append(current.Message?.Trim());

                current = current.InnerException;
                depth++;
            }

            return sb.ToString();
        }

        /// <summary>
        /// Determines whether an exception chain contains a provider HTTP 403/Forbidden marker.
        /// </summary>
        /// <param name="ex">The exception chain to inspect.</param>
        /// <returns><see langword="true"/> when a forbidden-status marker is found.</returns>
        private static bool ContainsForbiddenStatus(Exception ex)
        {
            if (ex == null)
            {
                return false;
            }

            var chain = FlattenExceptionMessages(ex);
            if (chain.Contains("Status: 403 (Forbidden)", StringComparison.OrdinalIgnoreCase)
                || chain.Contains("StatusCode: 403", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var has403 = chain.Contains("403", StringComparison.OrdinalIgnoreCase);
            var hasForbidden = chain.Contains("forbidden", StringComparison.OrdinalIgnoreCase)
                               || chain.Contains("禁止", StringComparison.OrdinalIgnoreCase)
                               || chain.Contains("拒绝", StringComparison.OrdinalIgnoreCase);

            return has403 && hasForbidden;
        }

        /// <summary>
        /// Determines whether a vector database type represents an in-memory store,
        /// including the legacy <c>VolatileInMemory</c> name.
        /// </summary>
        /// <param name="vectorDbType">The vector database type.</param>
        /// <returns><see langword="true"/> for an in-memory vector store.</returns>
        private static bool IsInMemoryVectorDbType(VectorDBType vectorDbType)
        {
            if (vectorDbType == VectorDBType.Memory)
            {
                return true;
            }

            //Legacy comment translated to English.
            var typeName = vectorDbType.ToString();
            return string.Equals(typeName, "VolatileInMemory", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Rehydrates the source document into an in-memory vector store before searching,
        /// because such stores do not retain data across independent runner instances.
        /// </summary>
        /// <param name="model">The embedding model configuration.</param>
        /// <param name="vectorDto">The target vector database metadata.</param>
        /// <param name="embeddingPayload">The persisted embedding payload containing source text.</param>
        /// <param name="promptResultId">The prompt-result identifier used as a source fallback.</param>
        /// <param name="scene">The diagnostic operation identifier.</param>
        /// <returns>A task that completes after the source is upserted when required.</returns>
        private async Task EnsureTextEmbeddingSourceForInMemorySearchAsync(
            AIModelDto model,
            AIVectorDto vectorDto,
            PromptTextEmbeddingResultPayload embeddingPayload,
            int promptResultId,
            string scene)
        {
            if (embeddingPayload == null || string.IsNullOrWhiteSpace(embeddingPayload.SourceText))
            {
                return;
            }

            var collectionName = (embeddingPayload.CollectionName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(collectionName))
            {
                return;
            }

            var sourceId = ResolveEmbeddingSourceId(embeddingPayload.UpsertSourceId, promptResultId);
            var sourceName = string.IsNullOrWhiteSpace(embeddingPayload.UpsertSourceName)
                ? $"PromptResult-{promptResultId}"
                : embeddingPayload.UpsertSourceName;
            var sourceLink = string.IsNullOrWhiteSpace(embeddingPayload.UpsertSourceName)
                ? $"PromptRange://PromptResult/{promptResultId}"
                : $"PromptRange://{embeddingPayload.UpsertSourceName}";

            var aiSettings = _aiModelService.Value.BuildSenparcAiSetting(model, vectorDto);
            var runnerName = $"PromptRange_EmbeddingEnsure_{promptResultId}_{CreateTraceToken()}";

            SenparcTrace.SendCustomLog(
                "PromptRange.AI.Attempt",
                $"{scene} InMemory 向量库查询前补写文档。Runner={runnerName}, Collection={collectionName}, SourceId={sourceId}");

            var iWantToRun = new AgentAiHandler(aiSettings)
                .IWantTo(aiSettings)
                .ConfigTextEmbeddingModel(runnerName, collectionName)
                .BuildKernel();
            ApplyEmbeddingRequestCompatibility(iWantToRun, model, scene);

            var store = iWantToRun.CreateTextSearchStore();
            await store.UpsertDocumentsAsync(new List<TextSearchDocument>
            {
                new TextSearchDocument
                {
                    SourceId = sourceId,
                    SourceName = sourceName,
                    SourceLink = sourceLink,
                    Text = embeddingPayload.SourceText
                }
            });
        }

        /// <summary>
        /// Resolves a persisted embedding source identifier, falling back to the prompt-result identifier.
        /// </summary>
        /// <param name="rawSourceId">The persisted source identifier.</param>
        /// <param name="promptResultId">The prompt-result identifier used as fallback.</param>
        /// <returns>A positive source identifier.</returns>
        private static ulong ResolveEmbeddingSourceId(string rawSourceId, int promptResultId)
        {
            if (ulong.TryParse(rawSourceId, out var parsed) && parsed > 0)
            {
                return parsed;
            }

            return (ulong)Math.Max(promptResultId, 1);
        }

        /// <summary>
        /// Determines whether an exception chain contains common TLS or connection-reset markers.
        /// </summary>
        /// <param name="ex">The exception chain to inspect.</param>
        /// <returns><see langword="true"/> when the chain indicates a transport-layer SSL failure.</returns>
        private static bool ContainsSslTransportError(Exception ex)
        {
            if (ex == null)
            {
                return false;
            }

            var chain = FlattenExceptionMessages(ex);
            if (string.IsNullOrWhiteSpace(chain))
            {
                return false;
            }

            return chain.Contains("ssl connection could not be established", StringComparison.OrdinalIgnoreCase)
                   || chain.Contains("authentication failed", StringComparison.OrdinalIgnoreCase)
                   || chain.Contains("connection reset by peer", StringComparison.OrdinalIgnoreCase)
                   || chain.Contains("transport connection", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Creates an embedding search runner, applies provider compatibility settings,
        /// executes the vector search, and maps the returned documents.
        /// </summary>
        /// <param name="model">The embedding model configuration.</param>
        /// <param name="vectorDto">The vector database metadata.</param>
        /// <param name="collectionName">The normalized collection name.</param>
        /// <param name="query">The text query.</param>
        /// <param name="topK">The maximum number of hits.</param>
        /// <param name="scene">The diagnostic operation identifier.</param>
        /// <returns>A task containing mapped search hits.</returns>
        private async Task<List<PromptTextEmbeddingSearchHitPayload>> SearchTextEmbeddingStoreAsync(
            AIModelDto model,
            AIVectorDto vectorDto,
            string collectionName,
            string query,
            int topK,
            string scene)
        {
            var aiSettings = _aiModelService.Value.BuildSenparcAiSetting(model, vectorDto);
            var runnerName = $"PromptRange_EmbeddingSearch_{model.Id}_{CreateTraceToken()}";

            SenparcTrace.SendCustomLog(
                "PromptRange.AI.Attempt",
                $"{scene} 开始请求。Runner={runnerName}, Model={BuildModelDiagnosticInfo(model)}, VectorDb={vectorDto?.Alias}, Collection={collectionName}, TopK={topK}");

            var iWantToRun = new AgentAiHandler(aiSettings)
                .IWantTo(aiSettings)
                .ConfigTextEmbeddingModel(runnerName, collectionName)
                .BuildKernel();
            ApplyEmbeddingRequestCompatibility(iWantToRun, model, scene);

            var store = iWantToRun.CreateTextSearchStore();
            var searchResults = await store.SearchAsync(query, topK);
            return MapTextEmbeddingSearchHits(searchResults);
        }

        /// <summary>
        /// Replaces the embedding generator when the selected model does not support
        /// the dimensions request parameter expected by the default client path.
        /// </summary>
        /// <param name="iWantToRun">The configured AI runner.</param>
        /// <param name="model">The embedding model configuration.</param>
        /// <param name="scene">The diagnostic operation identifier.</param>
        private static void ApplyEmbeddingRequestCompatibility(IWantToRun iWantToRun, AIModelDto model, string scene)
        {
            if (iWantToRun?.Kernel?.EmbeddingClient is not EmbeddingClient embeddingClient)
            {
                return;
            }

            if (SupportsEmbeddingDimensionsParameter(model))
            {
                return;
            }

            //Legacy comment translated to English.
            //Legacy comment translated to English.
            iWantToRun.Kernel.EmbeddingGenerator = embeddingClient.AsIEmbeddingGenerator(null);
            SenparcTrace.SendCustomLog(
                "PromptRange.AI.Embedding",
                $"{scene} 检测到模型不支持 dimensions 请求参数，已切换为无 dimensions 请求。Model={BuildModelDiagnosticInfo(model)}");
        }

        /// <summary>
        /// Determines whether the model identifier matches an embedding family known to accept
        /// the dimensions request parameter.
        /// </summary>
        /// <param name="model">The embedding model configuration.</param>
        /// <returns><see langword="true"/> when a supported model-family hint is present.</returns>
        private static bool SupportsEmbeddingDimensionsParameter(AIModelDto model)
        {
            if (model == null)
            {
                return false;
            }

            var hints = new[]
            {
                model.ModelId,
                model.DeploymentName,
                model.Alias
            };

            foreach (var hint in hints)
            {
                if (string.IsNullOrWhiteSpace(hint))
                {
                    continue;
                }

                var normalized = hint.Trim().ToLowerInvariant();
                if (normalized.Contains("text-embedding-3-small")
                    || normalized.Contains("text-embedding-3-large"))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Maps vector-store documents into the PromptRange search-hit payload shape.
        /// </summary>
        /// <param name="hits">The documents returned by the vector store.</param>
        /// <returns>A materialized list of mapped hits.</returns>
        private static List<PromptTextEmbeddingSearchHitPayload> MapTextEmbeddingSearchHits(IEnumerable<TextSearchDocument> hits)
        {
            if (hits == null)
            {
                return new List<PromptTextEmbeddingSearchHitPayload>();
            }

            return hits.Select(item => new PromptTextEmbeddingSearchHitPayload
            {
                SourceId = item?.SourceId.ToString() ?? string.Empty,
                SourceName = item?.SourceName ?? string.Empty,
                SourceLink = item?.SourceLink ?? string.Empty,
                Text = item?.Text ?? string.Empty,
                Score = item == null ? 0 : Convert.ToSingle(item.Score)
            }).ToList();
        }

        /// <summary>
        /// Builds a safe, bounded vector collection name from an explicit name or prompt/model metadata.
        /// </summary>
        /// <param name="rawCollectionName">The caller-supplied collection name.</param>
        /// <param name="promptItem">The prompt item used for a derived name.</param>
        /// <param name="model">The model used for a derived name.</param>
        /// <returns>A normalized collection name no longer than 128 characters.</returns>
        private static string BuildEmbeddingCollectionName(string rawCollectionName, PromptItemDto promptItem, AIModelDto model)
        {
            var source = rawCollectionName;
            if (string.IsNullOrWhiteSpace(source))
            {
                source = $"PromptRange_{promptItem?.RangeName}_{promptItem?.Tactic}_{BuildEmbeddingModelCollectionSuffix(model)}";
            }

            var normalized = Regex.Replace(source.Trim(), @"[^\w\-\.:]", "_");
            if (string.IsNullOrWhiteSpace(normalized))
            {
                normalized = "PromptRange_Embedding";
            }

            return normalized.Length > 128 ? normalized.Substring(0, 128) : normalized;
        }

        /// <summary>
        /// Builds a normalized, bounded model suffix for a derived embedding collection name.
        /// </summary>
        /// <param name="model">The model configuration to inspect.</param>
        /// <returns>A normalized suffix, or <c>default</c> when no model identity is available.</returns>
        private static string BuildEmbeddingModelCollectionSuffix(AIModelDto model)
        {
            var raw = model?.ModelId;
            if (string.IsNullOrWhiteSpace(raw))
            {
                raw = model?.DeploymentName;
            }
            if (string.IsNullOrWhiteSpace(raw))
            {
                raw = model?.Alias;
            }
            if (string.IsNullOrWhiteSpace(raw))
            {
                return "default";
            }

            var normalized = Regex.Replace(raw.Trim(), @"[^\w\-\.:]", "_");
            if (string.IsNullOrWhiteSpace(normalized))
            {
                normalized = "default";
            }

            return normalized.Length > 32 ? normalized.Substring(0, 32) : normalized;
        }

        /// <summary>
        /// Creates a positive process-wide embedding source identifier.
        /// </summary>
        /// <returns>A monotonically increasing source identifier.</returns>
        private static ulong CreateEmbeddingSourceId()
        {
            var next = Interlocked.Increment(ref _embeddingSourceCounter);
            if (next <= 0)
            {
                next = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                Interlocked.Exchange(ref _embeddingSourceCounter, next);
            }

            return (ulong)next;
        }

        /// <summary>
        /// Clamps a requested embedding search size to the supported range.
        /// </summary>
        /// <param name="rawTopK">The requested hit count.</param>
        /// <returns>A value between 1 and <see cref="MaxEmbeddingSearchTopK"/>.</returns>
        private static int NormalizeEmbeddingSearchTopK(int? rawTopK)
        {
            var topK = rawTopK ?? DefaultEmbeddingSearchTopK;
            if (topK < 1)
            {
                topK = 1;
            }

            if (topK > MaxEmbeddingSearchTopK)
            {
                topK = MaxEmbeddingSearchTopK;
            }

            return topK;
        }

        /// <summary>
        /// Normalizes a text-to-speech voice name and applies the default voice.
        /// </summary>
        /// <param name="rawVoice">The requested voice name.</param>
        /// <returns>A trimmed lowercase voice name.</returns>
        private static string NormalizeTextToSpeechVoice(string rawVoice)
        {
            return string.IsNullOrWhiteSpace(rawVoice) ? "alloy" : rawVoice.Trim().ToLowerInvariant();
        }

        /// <summary>
        /// Restricts a text-to-speech format to the supported output formats.
        /// </summary>
        /// <param name="rawFormat">The requested audio format.</param>
        /// <returns>A supported lowercase format, defaulting to <c>mp3</c>.</returns>
        private static string NormalizeTextToSpeechFormat(string rawFormat)
        {
            return rawFormat?.Trim().ToLowerInvariant() switch
            {
                "mp3" => "mp3",
                "opus" => "opus",
                "aac" => "aac",
                "flac" => "flac",
                "wav" => "wav",
                "pcm" => "pcm",
                _ => "mp3"
            };
        }

        /// <summary>
        /// Normalizes a text-to-speech speed ratio to the supported range.
        /// </summary>
        /// <param name="rawSpeed">The requested speed ratio.</param>
        /// <returns>A finite speed ratio between 0.5 and 2.0.</returns>
        private static float NormalizeTextToSpeechSpeed(float? rawSpeed)
        {
            var speed = rawSpeed ?? 1.0f;
            if (float.IsNaN(speed) || float.IsInfinity(speed))
            {
                speed = 1.0f;
            }

            return Math.Clamp(speed, 0.5f, 2.0f);
        }

        /// <summary>
        /// Resolves an existing application audio asset or decodes and saves a Base64 upload
        /// for speech-to-text processing.
        /// </summary>
        /// <param name="options">The speech-to-text audio source options.</param>
        /// <returns>A task containing the absolute path, relative path, file name, content type, and byte length.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the source is missing, invalid, outside the allowed directory, or unavailable.</exception>
        private async Task<(string AudioPath, string AudioRelativePath, string AudioFileName, string AudioContentType, long AudioBytesLength)> ResolveSpeechToTextAudioAsync(
            PromptSpeechToTextExecutionOptions options)
        {
            if (options == null)
            {
                throw new NcfExceptionBase("STT 需要上传音频文件");
            }

            if (!string.IsNullOrWhiteSpace(options.AudioLocalRelativePath))
            {
                var normalizedRelativePath = NormalizePromptAssetRelativePath(options.AudioLocalRelativePath);
                if (string.IsNullOrWhiteSpace(normalizedRelativePath))
                {
                    throw new NcfExceptionBase("STT 音频路径无效");
                }

                if (!normalizedRelativePath.StartsWith("PromptRange/SpeechToText/Input", StringComparison.OrdinalIgnoreCase))
                {
                    throw new NcfExceptionBase("STT 音频路径不合法");
                }

                var fullPath = BuildAppDataAbsolutePath(normalizedRelativePath);
                if (!File.Exists(fullPath))
                {
                    throw new NcfExceptionBase("STT 音频文件不存在，请重新上传");
                }

                var fileInfo = new FileInfo(fullPath);
                var existingAudioContentType = DetectAudioContentType(Path.GetExtension(fullPath));
                return (
                    fullPath,
                    normalizedRelativePath,
                    fileInfo.Name,
                    existingAudioContentType,
                    fileInfo.Length);
            }

            if (string.IsNullOrWhiteSpace(options.AudioBase64))
            {
                throw new NcfExceptionBase("STT 需要上传音频文件");
            }

            var audioBytes = DecodeAudioBase64(options.AudioBase64, out var audioContentTypeFromPayload);
            if (audioBytes == null || audioBytes.Length == 0)
            {
                throw new NcfExceptionBase("上传的 STT 音频内容为空");
            }

            var extension = ResolveAudioExtension(options.AudioFileName, audioContentTypeFromPayload);
            var localRelativePath = await SavePromptAudioToAppDataAsync(
                audioBytes,
                "SpeechToText/Input",
                extension,
                "stt_input");
            var audioPath = BuildAppDataAbsolutePath(localRelativePath);
            var audioFileName = string.IsNullOrWhiteSpace(options.AudioFileName)
                ? Path.GetFileName(audioPath)
                : options.AudioFileName.Trim();
            var contentType = DetectAudioContentType(extension);

            return (
                audioPath,
                localRelativePath,
                audioFileName,
                contentType,
                audioBytes.LongLength);
        }

        /// <summary>
        /// Decodes a raw or data-URI Base64 audio payload and extracts its declared content type.
        /// </summary>
        /// <param name="rawAudioBase64">The Base64 payload or data URI.</param>
        /// <param name="contentType">Receives the data-URI content type when declared.</param>
        /// <returns>The decoded bytes, or <see langword="null"/> for empty input.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the payload is not valid Base64.</exception>
        private static byte[] DecodeAudioBase64(string rawAudioBase64, out string contentType)
        {
            contentType = null;
            if (string.IsNullOrWhiteSpace(rawAudioBase64))
            {
                return null;
            }

            var payload = rawAudioBase64.Trim();
            if (payload.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                var commaIndex = payload.IndexOf(',', StringComparison.Ordinal);
                if (commaIndex > 5)
                {
                    var meta = payload.Substring(5, commaIndex - 5);
                    var split = meta.Split(';', StringSplitOptions.RemoveEmptyEntries);
                    contentType = split.Length > 0 ? split[0] : null;
                    payload = payload.Substring(commaIndex + 1);
                }
            }

            try
            {
                return Convert.FromBase64String(payload);
            }
            catch (FormatException ex)
            {
                throw new NcfExceptionBase("上传的 STT 音频 Base64 格式不正确", ex);
            }
        }

        /// <summary>
        /// Resolves an audio file extension from the file name or MIME content type.
        /// </summary>
        /// <param name="fileName">The optional original file name.</param>
        /// <param name="contentType">The optional MIME content type.</param>
        /// <returns>A normalized extension, defaulting to <c>.mp3</c>.</returns>
        private static string ResolveAudioExtension(string fileName, string contentType)
        {
            var extension = Path.GetExtension(fileName);
            if (!string.IsNullOrWhiteSpace(extension))
            {
                return extension;
            }

            return contentType?.Trim().ToLowerInvariant() switch
            {
                "audio/mpeg" => ".mp3",
                "audio/mp3" => ".mp3",
                "audio/mp4" => ".mp4",
                "audio/x-m4a" => ".m4a",
                "audio/webm" => ".webm",
                "audio/wav" => ".wav",
                "audio/x-wav" => ".wav",
                "audio/flac" => ".flac",
                "audio/ogg" => ".ogg",
                "audio/oga" => ".oga",
                "audio/aac" => ".aac",
                _ => ".mp3"
            };
        }

        /// <summary>
        /// Converts a supported text-to-speech format into a file extension.
        /// </summary>
        /// <param name="format">The requested audio format.</param>
        /// <returns>The corresponding normalized extension.</returns>
        private static string NormalizeAudioExtensionByFormat(string format)
        {
            var normalizedFormat = NormalizeTextToSpeechFormat(format);
            return normalizedFormat switch
            {
                "mp3" => ".mp3",
                "opus" => ".opus",
                "aac" => ".aac",
                "flac" => ".flac",
                "wav" => ".wav",
                "pcm" => ".pcm",
                _ => ".mp3"
            };
        }

        /// <summary>
        /// Maps an audio extension to its MIME content type.
        /// </summary>
        /// <param name="extension">The audio extension.</param>
        /// <returns>The matching MIME type, or <c>application/octet-stream</c> when unknown.</returns>
        private static string DetectAudioContentType(string extension)
        {
            return extension?.Trim().ToLowerInvariant() switch
            {
                ".mp3" => "audio/mpeg",
                ".opus" => "audio/opus",
                ".aac" => "audio/aac",
                ".flac" => "audio/flac",
                ".wav" => "audio/wav",
                ".pcm" => "audio/L16",
                ".m4a" => "audio/x-m4a",
                ".mp4" => "audio/mp4",
                ".webm" => "audio/webm",
                ".oga" => "audio/oga",
                ".ogg" => "audio/ogg",
                _ => "application/octet-stream"
            };
        }

        /// <summary>
        /// Saves audio bytes under the dated PromptRange App_Data directory and returns
        /// the application-relative asset path.
        /// </summary>
        /// <param name="audioBytes">The audio bytes to save.</param>
        /// <param name="subDirectory">The PromptRange subdirectory below the dated root.</param>
        /// <param name="extension">The desired audio extension.</param>
        /// <param name="filePrefix">The generated file-name prefix.</param>
        /// <returns>A task containing the normalized relative asset path.</returns>
        private static async Task<string> SavePromptAudioToAppDataAsync(
            byte[] audioBytes,
            string subDirectory,
            string extension,
            string filePrefix)
        {
            var normalizedExtension = NormalizeAudioExtension(extension);
            var now = SystemTime.Now;
            var relativeDirectory = Path.Combine(
                "PromptRange",
                subDirectory,
                now.ToString("yyyy"),
                now.ToString("MM"),
                now.ToString("dd"));
            var appDataRoot = Path.Combine(Directory.GetCurrentDirectory(), "App_Data");
            var saveDirectory = Path.Combine(appDataRoot, relativeDirectory);
            Directory.CreateDirectory(saveDirectory);

            var fileName = $"{filePrefix}_{now:HHmmssfff}_{Guid.NewGuid():N}{normalizedExtension}";
            var fullPath = Path.Combine(saveDirectory, fileName);
            await File.WriteAllBytesAsync(fullPath, audioBytes);

            var relativePath = Path.Combine(relativeDirectory, fileName);
            return relativePath.Replace('\\', '/');
        }

        /// <summary>
        /// Builds the API URL used to retrieve a locally stored PromptRange audio asset.
        /// </summary>
        /// <param name="localRelativePath">The application-relative asset path.</param>
        /// <returns>An escaped PromptRange audio retrieval URL.</returns>
        private static string BuildPromptAudioApiUrl(string localRelativePath)
        {
            var normalizedPath = (localRelativePath ?? string.Empty)
                .Replace('\\', '/')
                .TrimStart('/');
            var escapedPath = Uri.EscapeDataString(normalizedPath);
            return $"/api/Senparc.Xncf.PromptRange/PromptAudio/Get?path={escapedPath}";
        }

        /// <summary>
        /// Normalizes an audio extension and applies the MP3 default.
        /// </summary>
        /// <param name="extension">The extension to normalize.</param>
        /// <returns>A lowercase extension beginning with a period.</returns>
        private static string NormalizeAudioExtension(string extension)
        {
            if (string.IsNullOrWhiteSpace(extension))
            {
                return ".mp3";
            }

            return extension.StartsWith(".", StringComparison.Ordinal)
                ? extension.Trim().ToLowerInvariant()
                : $".{extension.Trim().ToLowerInvariant()}";
        }

        /// <summary>
        /// Normalizes an application-relative asset path and rejects parent-directory traversal.
        /// </summary>
        /// <param name="path">The path to normalize.</param>
        /// <returns>The normalized relative path, or <see langword="null"/> when traversal is detected.</returns>
        private static string NormalizePromptAssetRelativePath(string path)
        {
            var normalized = (path ?? string.Empty).Trim().Replace('\\', '/');
            while (normalized.StartsWith("/", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(1);
            }

            if (normalized.Contains("../", StringComparison.Ordinal) ||
                normalized.Contains("..\\", StringComparison.Ordinal))
            {
                return null;
            }

            return normalized;
        }

        /// <summary>
        /// Resolves an allowed PromptRange asset path below the application App_Data directory.
        /// </summary>
        /// <param name="relativePath">The application-relative asset path.</param>
        /// <returns>The normalized absolute file-system path.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the path is invalid or escapes App_Data.</exception>
        private static string BuildAppDataAbsolutePath(string relativePath)
        {
            var appDataRoot = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "App_Data"));
            var normalizedPath = NormalizePromptAssetRelativePath(relativePath)
                ?? throw new NcfExceptionBase("文件路径不合法");

            var fullPath = Path.GetFullPath(Path.Combine(appDataRoot, normalizedPath.Replace('/', Path.DirectorySeparatorChar)));
            var expectedPrefix = appDataRoot.EndsWith(Path.DirectorySeparatorChar)
                ? appDataRoot
                : appDataRoot + Path.DirectorySeparatorChar;

            if (!fullPath.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
            {
                throw new NcfExceptionBase("文件路径越界");
            }

            return fullPath;
        }

        /// <summary>
        /// Builds the persisted image payload, preferring locally saved image bytes and
        /// retaining a provider URL when only a remote URI is available.
        /// </summary>
        /// <param name="prompt">The original image prompt.</param>
        /// <param name="revisedPrompt">The provider-revised prompt, when supplied.</param>
        /// <param name="imageBytes">The provider image bytes, when supplied.</param>
        /// <param name="imageUri">The provider image URI, when supplied.</param>
        /// <returns>A task containing the normalized image result payload.</returns>
        private async Task<PromptTextToImageResultPayload> BuildTextToImagePayloadAsync(
            string prompt,
            string revisedPrompt,
            BinaryData imageBytes,
            Uri imageUri)
        {
            var payload = new PromptTextToImageResultPayload
            {
                Prompt = prompt,
                RevisedPrompt = revisedPrompt,
                RemoteImageUrl = imageUri?.ToString(),
                Width = DefaultTextToImageWidth,
                Height = DefaultTextToImageHeight,
                StorageType = TextToImageStorageTypeNone
            };

            var imageBinary = imageBytes?.ToArray();
            if (imageBinary != null && imageBinary.Length > 0)
            {
                var (extension, contentType) = DetectImageFormat(imageBinary, payload.RemoteImageUrl);
                var localRelativePath = await SaveImageToAppDataAsync(imageBinary, extension);
                payload.StorageType = TextToImageStorageTypeLocal;
                payload.LocalRelativePath = localRelativePath;
                payload.ContentType = contentType;
                payload.ImageUrl = BuildPromptImageApiUrl(localRelativePath);
                return payload;
            }

            if (!string.IsNullOrWhiteSpace(payload.RemoteImageUrl))
            {
                payload.StorageType = TextToImageStorageTypeRemote;
                payload.ContentType = DetectImageContentTypeFromUrl(payload.RemoteImageUrl) ?? "image/png";
                payload.ImageUrl = payload.RemoteImageUrl;
            }

            return payload;
        }

        /// <summary>
        /// Saves image bytes under the dated PromptRange App_Data directory.
        /// </summary>
        /// <param name="imageBytes">The image bytes to save.</param>
        /// <param name="extension">The image extension.</param>
        /// <returns>A task containing the normalized relative asset path.</returns>
        private static async Task<string> SaveImageToAppDataAsync(byte[] imageBytes, string extension)
        {
            var normalizedExtension = NormalizeImageExtension(extension);
            var now = SystemTime.Now;
            var relativeDirectory = Path.Combine(
                "PromptRange",
                "TextToImage",
                now.ToString("yyyy"),
                now.ToString("MM"),
                now.ToString("dd"));
            var appDataRoot = Path.Combine(Directory.GetCurrentDirectory(), "App_Data");
            var saveDirectory = Path.Combine(appDataRoot, relativeDirectory);
            Directory.CreateDirectory(saveDirectory);

            var fileName = $"img_{now:HHmmssfff}_{Guid.NewGuid():N}{normalizedExtension}";
            var fullPath = Path.Combine(saveDirectory, fileName);
            await File.WriteAllBytesAsync(fullPath, imageBytes);

            var relativePath = Path.Combine(relativeDirectory, fileName);
            return relativePath.Replace('\\', '/');
        }

        /// <summary>
        /// Builds the API URL used to retrieve a locally stored PromptRange image asset.
        /// </summary>
        /// <param name="localRelativePath">The application-relative asset path.</param>
        /// <returns>An escaped PromptRange image retrieval URL.</returns>
        private static string BuildPromptImageApiUrl(string localRelativePath)
        {
            var normalizedPath = (localRelativePath ?? string.Empty)
                .Replace('\\', '/')
                .TrimStart('/');
            var escapedPath = Uri.EscapeDataString(normalizedPath);
            return $"/api/Senparc.Xncf.PromptRange/PromptImage/Get?path={escapedPath}";
        }

        /// <summary>
        /// Normalizes an image extension and applies the PNG default.
        /// </summary>
        /// <param name="extension">The extension to normalize.</param>
        /// <returns>A lowercase extension beginning with a period.</returns>
        private static string NormalizeImageExtension(string extension)
        {
            if (string.IsNullOrWhiteSpace(extension))
            {
                return ".png";
            }

            return extension.StartsWith(".", StringComparison.Ordinal)
                ? extension.ToLowerInvariant()
                : $".{extension.ToLowerInvariant()}";
        }

        /// <summary>
        /// Detects a common image format from magic bytes, then falls back to the remote URL extension.
        /// </summary>
        /// <param name="imageBytes">The image bytes to inspect.</param>
        /// <param name="remoteImageUrl">An optional remote URL used as a secondary hint.</param>
        /// <returns>The selected file extension and MIME content type.</returns>
        private static (string Extension, string ContentType) DetectImageFormat(byte[] imageBytes, string remoteImageUrl)
        {
            if (imageBytes != null && imageBytes.Length >= 8)
            {
                if (imageBytes[0] == 0x89 && imageBytes[1] == 0x50 && imageBytes[2] == 0x4E && imageBytes[3] == 0x47)
                {
                    return (".png", "image/png");
                }

                if (imageBytes[0] == 0xFF && imageBytes[1] == 0xD8)
                {
                    return (".jpg", "image/jpeg");
                }

                if (imageBytes[0] == 0x47 && imageBytes[1] == 0x49 && imageBytes[2] == 0x46 && imageBytes[3] == 0x38)
                {
                    return (".gif", "image/gif");
                }

                if (imageBytes[0] == 0x52 && imageBytes[1] == 0x49 && imageBytes[2] == 0x46 && imageBytes[3] == 0x46
                    && imageBytes[8] == 0x57 && imageBytes[9] == 0x45 && imageBytes[10] == 0x42 && imageBytes[11] == 0x50)
                {
                    return (".webp", "image/webp");
                }
            }

            var contentTypeFromUrl = DetectImageContentTypeFromUrl(remoteImageUrl);
            if (!string.IsNullOrWhiteSpace(contentTypeFromUrl))
            {
                return contentTypeFromUrl switch
                {
                    "image/jpeg" => (".jpg", "image/jpeg"),
                    "image/gif" => (".gif", "image/gif"),
                    "image/webp" => (".webp", "image/webp"),
                    _ => (".png", "image/png")
                };
            }

            return (".png", "image/png");
        }

        /// <summary>
        /// Detects an image MIME type from the absolute URL path extension.
        /// </summary>
        /// <param name="remoteImageUrl">The remote image URL.</param>
        /// <returns>The detected MIME type, or <see langword="null"/> when it cannot be determined.</returns>
        private static string DetectImageContentTypeFromUrl(string remoteImageUrl)
        {
            if (string.IsNullOrWhiteSpace(remoteImageUrl))
            {
                return null;
            }

            if (!Uri.TryCreate(remoteImageUrl, UriKind.Absolute, out var uri))
            {
                return null;
            }

            var extension = Path.GetExtension(uri.AbsolutePath)?.ToLowerInvariant();
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                ".png" => "image/png",
                _ => null
            };
        }

        /// <summary>
        /// Estimates token usage from text length using the service's conservative four-character approximation.
        /// </summary>
        /// <param name="text">The text whose estimated token count is required.</param>
        /// <returns>Zero for empty input; otherwise, at least one estimated token.</returns>
        private static int EstimateTokenCount(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return 0;
            }

            var effectiveLength = text.Trim().Length;
            return Math.Max(1, (int)Math.Ceiling(effectiveLength / 4d));
        }

        /// <summary>
        /// Extracts scoreable text from a stored result, translating structured image,
        /// speech, and embedding payloads into diagnostic text when possible.
        /// </summary>
        /// <param name="promptResult">The stored result to convert.</param>
        /// <returns>The text submitted to the scoring evaluator.</returns>
        private string GetResultTextForScoring(PromptResult promptResult)
        {
            var fallbackResult = promptResult?.ResultString ?? string.Empty;
            if (promptResult == null)
            {
                return fallbackResult;
            }

            if (promptResult.TestType == TestType.Graph && TryParseTextToImagePayload(promptResult.ResultString, out var payload))
            {
                var details = new List<string>();
                if (!string.IsNullOrWhiteSpace(payload.RevisedPrompt))
                {
                    details.Add($"RevisedPrompt: {payload.RevisedPrompt}");
                }

                if (!string.IsNullOrWhiteSpace(payload.Prompt))
                {
                    details.Add($"Prompt: {payload.Prompt}");
                }

                if (!string.IsNullOrWhiteSpace(payload.ImageUrl))
                {
                    details.Add($"ImageUrl: {payload.ImageUrl}");
                }

                if (!string.IsNullOrWhiteSpace(payload.RemoteImageUrl))
                {
                    details.Add($"RemoteImageUrl: {payload.RemoteImageUrl}");
                }

                return details.Count > 0 ? string.Join(Environment.NewLine, details) : fallbackResult;
            }

            if (TryParseSpeechToTextPayload(promptResult.ResultString, out var sttPayload))
            {
                return sttPayload.Transcript ?? fallbackResult;
            }

            if (TryParseTextToSpeechPayload(promptResult.ResultString, out var ttsPayload))
            {
                return ttsPayload.Text ?? fallbackResult;
            }

            if (TryParseTextEmbeddingPayload(promptResult.ResultString, out var embeddingPayload))
            {
                var details = new List<string>
                {
                    $"Collection: {embeddingPayload.CollectionName}",
                    $"VectorDb: {embeddingPayload.VectorDbAlias}",
                    $"Text: {embeddingPayload.SourceText}"
                };
                if (embeddingPayload.SearchHits != null && embeddingPayload.SearchHits.Count > 0)
                {
                    details.AddRange(embeddingPayload.SearchHits.Select(z => $"Hit[{z.Score:0.###}]: {z.Text}"));
                }
                return string.Join(Environment.NewLine, details);
            }

            return fallbackResult;
        }

        /// <summary>
        /// Attempts to deserialize and validate a structured text-to-image result payload.
        /// </summary>
        /// <param name="rawResult">The serialized result text.</param>
        /// <param name="payload">Receives the payload when parsing and type validation succeed.</param>
        /// <returns><see langword="true"/> when a valid text-to-image payload is found.</returns>
        private static bool TryParseTextToImagePayload(string rawResult, out PromptTextToImageResultPayload payload)
        {
            payload = null;
            if (string.IsNullOrWhiteSpace(rawResult))
            {
                return false;
            }

            try
            {
                payload = JsonSerializer.Deserialize<PromptTextToImageResultPayload>(
                    rawResult,
                    PromptResultJsonSerializerOptions);
                return payload != null
                       && string.Equals(payload.ResultType, TextToImageResultTypeTag, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                payload = null;
                return false;
            }
        }

        /// <summary>
        /// Attempts to deserialize and validate a structured text-to-speech result payload.
        /// </summary>
        /// <param name="rawResult">The serialized result text.</param>
        /// <param name="payload">Receives the payload when parsing and type validation succeed.</param>
        /// <returns><see langword="true"/> when a valid text-to-speech payload is found.</returns>
        private static bool TryParseTextToSpeechPayload(string rawResult, out PromptTextToSpeechResultPayload payload)
        {
            payload = null;
            if (string.IsNullOrWhiteSpace(rawResult))
            {
                return false;
            }

            try
            {
                payload = JsonSerializer.Deserialize<PromptTextToSpeechResultPayload>(
                    rawResult,
                    PromptResultJsonSerializerOptions);
                return payload != null
                       && string.Equals(payload.ResultType, TextToSpeechResultTypeTag, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                payload = null;
                return false;
            }
        }

        /// <summary>
        /// Attempts to deserialize and validate a structured speech-to-text result payload.
        /// </summary>
        /// <param name="rawResult">The serialized result text.</param>
        /// <param name="payload">Receives the payload when parsing and type validation succeed.</param>
        /// <returns><see langword="true"/> when a valid speech-to-text payload is found.</returns>
        private static bool TryParseSpeechToTextPayload(string rawResult, out PromptSpeechToTextResultPayload payload)
        {
            payload = null;
            if (string.IsNullOrWhiteSpace(rawResult))
            {
                return false;
            }

            try
            {
                payload = JsonSerializer.Deserialize<PromptSpeechToTextResultPayload>(
                    rawResult,
                    PromptResultJsonSerializerOptions);
                return payload != null
                       && string.Equals(payload.ResultType, SpeechToTextResultTypeTag, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                payload = null;
                return false;
            }
        }

        /// <summary>
        /// Attempts to deserialize and validate a structured text-embedding result payload.
        /// </summary>
        /// <param name="rawResult">The serialized result text.</param>
        /// <param name="payload">Receives the payload when parsing and type validation succeed.</param>
        /// <returns><see langword="true"/> when a valid text-embedding payload is found.</returns>
        private static bool TryParseTextEmbeddingPayload(string rawResult, out PromptTextEmbeddingResultPayload payload)
        {
            payload = null;
            if (string.IsNullOrWhiteSpace(rawResult))
            {
                return false;
            }

            try
            {
                payload = JsonSerializer.Deserialize<PromptTextEmbeddingResultPayload>(
                    rawResult,
                    PromptResultJsonSerializerOptions);
                return payload != null
                       && string.Equals(payload.ResultType, TextEmbeddingResultTypeTag, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                payload = null;
                return false;
            }
        }

        /// <summary>
        /// Deletes all prompt results belonging to the supplied prompt-item identifiers.
        /// </summary>
        /// <param name="ids">The prompt-item identifiers whose results should be removed.</param>
        /// <returns>A task that completes after deletion.</returns>
        public async Task<Boolean> BatchDeleteWithItemId(List<int> ids)
        {
            foreach (var id in ids)
            {
                try
                {
                    await this.DeleteAllAsync(res => res.PromptItemId == id);
                }
                catch (Exception e)
                {
                    throw new NcfExceptionBase($"删除{id}对应的结果失败, msg: {e.Message}");
                }
            }

            return true;
        }

        /// <summary>
        /// Builds AgentKernel chat-client options with an in-memory chat-history provider.
        /// </summary>
        /// <param name="chatOptions">The chat-generation options to attach.</param>
        /// <returns>AgentKernel chat-client options for the request.</returns>
        private static ChatClientAgentOptions BuildChatClientAgentOptions(ChatOptions chatOptions)
        {
            return new ChatClientAgentOptions
            {
                ChatOptions = chatOptions,
                ChatHistoryProvider = new InMemoryChatHistoryProvider(new InMemoryChatHistoryProviderOptions())
            };
        }

        /// <summary>
        /// Converts stored chat-message DTOs into Microsoft.Extensions.AI chat messages.
        /// </summary>
        /// <param name="chatHistory">The stored conversation history.</param>
        /// <returns>A materialized chat-message list, empty for null or empty history.</returns>
        private static List<ChatMessage> BuildChatMessagesFromDto(List<ChatMessageDto> chatHistory)
        {
            if (chatHistory == null || chatHistory.Count == 0)
            {
                return new List<ChatMessage>();
            }

            return chatHistory.Select(z => new ChatMessage(
                NormalizeChatRole(z.Role),
                z.Content ?? string.Empty)).ToList();
        }

        /// <summary>
        /// Maps a persisted role name to a supported <see cref="ChatRole"/>, defaulting unknown
        /// or empty values to the user role.
        /// </summary>
        /// <param name="role">The persisted role name.</param>
        /// <returns>The normalized chat role.</returns>
        private static ChatRole NormalizeChatRole(string role)
        {
            if (string.IsNullOrWhiteSpace(role))
            {
                return ChatRole.User;
            }

            return role.Trim().ToLowerInvariant() switch
            {
                "assistant" => ChatRole.Assistant,
                "system" => ChatRole.System,
                _ => ChatRole.User
            };
        }

        /// <summary>
        /// Recalculates evaluation scores for results belonging to one prompt item.
        /// </summary>
        /// <param name="promptItemId">The prompt-item identifier to rescore.</param>
        /// <returns><see langword="true"/> when score updates complete successfully.</returns>
        public async Task<bool> UpdateEvalScoreAsync(int promptItemId)
        {
            var promptItem = await _promptItemService.GetObjectAsync(p => p.Id == promptItemId) ??
                             throw new NcfExceptionBase("找不到对应的promptItem");

            List<PromptResult> promptResults = await this.GetFullListAsync(
                p => p.PromptItemId == promptItemId && p.FinalScore >= 0
            );

            if (promptResults.Count == 0)
            {
                //Legacy comment translated to English.
                return false;
            }

            decimal avg = promptResults.Average(r => r.FinalScore);
            promptItem.UpdateEvalAvgScore(avg);

            decimal max = promptResults.Max(r => r.FinalScore);
            promptItem.UpdateEvalMaxScore(max);

            await _promptItemService.SaveObjectAsync(promptItem);

            return true;
        }

        private sealed class PromptTextToImageResultPayload
        {
            [JsonPropertyName("__promptRangeResultType")]
            public string ResultType { get; set; } = TextToImageResultTypeTag;

            public string StorageType { get; set; } = TextToImageStorageTypeNone;

            public string Prompt { get; set; }

            public string RevisedPrompt { get; set; }

            public string ImageUrl { get; set; }

            public string RemoteImageUrl { get; set; }

            public string LocalRelativePath { get; set; }

            public string ContentType { get; set; }

            public int Width { get; set; } = DefaultTextToImageWidth;

            public int Height { get; set; } = DefaultTextToImageHeight;

            public string TokenStatSource { get; set; } = "Estimated";
        }

        private sealed class PromptTextToSpeechResultPayload
        {
            [JsonPropertyName("__promptRangeResultType")]
            public string ResultType { get; set; } = TextToSpeechResultTypeTag;

            public string StorageType { get; set; } = PromptAudioStorageTypeNone;

            public string Text { get; set; }

            public string Voice { get; set; }

            public string Format { get; set; }

            public float SpeedRatio { get; set; } = 1.0f;

            public string AudioUrl { get; set; }

            public string LocalRelativePath { get; set; }

            public string ContentType { get; set; }

            public long AudioBytesLength { get; set; }

            public string TokenStatSource { get; set; } = "Estimated";
        }

        private sealed class PromptSpeechToTextResultPayload
        {
            [JsonPropertyName("__promptRangeResultType")]
            public string ResultType { get; set; } = SpeechToTextResultTypeTag;

            public string Transcript { get; set; }

            public string Language { get; set; }

            public string Duration { get; set; }

            public string SourceAudioUrl { get; set; }

            public string SourceAudioLocalRelativePath { get; set; }

            public string SourceAudioFileName { get; set; }

            public string SourceAudioContentType { get; set; }

            public long SourceAudioBytesLength { get; set; }

            public string TokenStatSource { get; set; } = "Estimated";
        }

        private sealed class PromptTextEmbeddingResultPayload
        {
            [JsonPropertyName("__promptRangeResultType")]
            public string ResultType { get; set; } = TextEmbeddingResultTypeTag;

            public int VectorDbId { get; set; }

            public string VectorDbAlias { get; set; }

            public string VectorDbType { get; set; }

            public string CollectionName { get; set; }

            public string SourceText { get; set; }

            public int SourceTextLength { get; set; }

            public int EmbeddingDimension { get; set; }

            public string UpsertSourceId { get; set; }

            public string UpsertSourceName { get; set; }

            public string SearchQuery { get; set; }

            public int SearchTopK { get; set; } = DefaultEmbeddingSearchTopK;

            public List<PromptTextEmbeddingSearchHitPayload> SearchHits { get; set; } = new();

            public string TokenStatSource { get; set; } = "Estimated";
        }

        private sealed class PromptTextEmbeddingSearchHitPayload
        {
            public string SourceId { get; set; }

            public string SourceName { get; set; }

            public string SourceLink { get; set; }

            public string Text { get; set; }

            public float Score { get; set; }
        }
    }
}
