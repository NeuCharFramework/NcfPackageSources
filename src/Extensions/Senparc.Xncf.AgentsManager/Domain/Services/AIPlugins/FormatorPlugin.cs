/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FormatorPlugin.cs
    File description: Related implementation.

    Created by: Senparc - 20250125

    Modified by: Senparc - 20260701
    Change description: v0.11.0-preview2 synchronize changes within the master/main baseline and complete recursive dependency version handling

    Modified by: Senparc - 20260702
    Change description: v0.11.0-preview2 synchronize changes within the master/main baseline and complete recursive dependency version handling

    Modified by: Senparc - 20260717
    Change description: v0.12.0-preview6 Updated module behavior and related support.

    Modified by: Senparc - 20261021
    Change description: v0.19.0 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.19.1 add AITokenUsageRecorder and related services for token usage tracking

    Modified by: Senparc - 20261119
    Change description: v0.19.4 Localized agent management and task surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.0.0 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Add admin chat-tool task orchestration and MCP-aware chat improvements.

----------------------------------------------------------------*/

using Microsoft.SemanticKernel;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Senparc.AI.Entities;
using Senparc.AI.AgentKernel;
using Senparc.AI.AgentKernel.Handlers;
using Senparc.Xncf.AIKernel.Domain.Services;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Senparc.Xncf.AgentsManager.Domain.Services.AIPlugins
{
    public class FormatorPlugin
    {

        /// <summary>
        /// Counts the UTF-16 characters in the supplied text.
        /// </summary>
        /// <param name="text">The source text to measure.</param>
        /// <returns>The source text length.</returns>
        [KernelFunction, LocalizedDescription(typeof(AgentsManagerResource), "Agents.Plugin.TextLength.Description")]
        public async Task<int> Calc(
            [LocalizedDescription(typeof(AgentsManagerResource), "Agents.Plugin.OriginalText")]
            string text
            )
        {
            Console.WriteLine("收到原文：" + text);
            return text.Length;
        }
    }

    public class TranslatorPlugin
    {
        private readonly AIModelService _aiModelService;

        /// <summary>
        /// Initializes the translation plugin with the model execution service.
        /// </summary>
        /// <param name="aiModelService">The service used to execute translation requests.</param>
        public TranslatorPlugin(AIModelService aiModelService)
        {
            _aiModelService = aiModelService;
        }

        /// <summary>
        /// Translates the supplied text into the requested language through the configured AI model.
        /// </summary>
        /// <param name="text">The source text.</param>
        /// <param name="language">The target language.</param>
        /// <returns>The translated text returned by the model.</returns>
        [KernelFunction, LocalizedDescription(typeof(AgentsManagerResource), "Agents.Plugin.Translate.Description")]
        public async Task<string> Translate(
            [LocalizedDescription(typeof(AgentsManagerResource), "Agents.Plugin.OriginalText")]
            string text,
            [LocalizedDescription(typeof(AgentsManagerResource), "Agents.Plugin.TargetLanguage")]
            string language
            )
        {

            Console.WriteLine("收到翻译原文：" + text);
            Console.WriteLine("翻译语言：" + language);
            var parameter = new PromptConfigParameter()
            {
                MaxTokens = 3000,
                Temperature = 0.3,
                TopP = 0.3,
            };

            //await Console.Out.WriteLineAsync(localResponse);
            //var remoteResponse = await huggingFaceRemote.CompleteAsync(Input);
            // modelName: "gpt-4-32k"*/
            var _agentAiHandler = new AgentAiHandler(Senparc.AI.Config.SenparcAiSetting);

            // Use AgentKernel-style configuration (similar to PromptOptimizationKernelFallbackService)
            var iWantToRun = _agentAiHandler
                                .IWantTo()
                                .ConfigChatModel("TranslatorPlugin", new ChatClientAgentOptions()
                                {
                                    ChatOptions = new ChatOptions()
                                    {
                                        Instructions = AgentsManagerResource.Format(
                                            "Agents.Plugin.Translate.Instructions",
                                            "你是一位熟悉“{0}”的专业翻译，请准确翻译用户提供的文本，只输出译文。",
                                            language),
                                        MaxOutputTokens = parameter.MaxTokens > 0 ? (int)parameter.MaxTokens : 3000,
                                        Temperature = (float)parameter.Temperature,
                                        TopP = (float)parameter.TopP
                                    }
                                }).BuildKernel();

            // Create a chat request and run it via the Kernel chat path
            var aiRequest = iWantToRun.CreateRequest(text, iWantToRun.Kernel.AgentSession);
            // ensure request uses replaced prompt (if any templating is used)
            aiRequest.RequestContent = aiRequest.ReplacePrompt();
            var runResult = await _aiModelService.RunChatWithUsageAsync(
                iWantToRun,
                aiRequest,
                modelAlias: "AgentsManager.TranslatorPlugin",
                source: "AgentsManager.TranslatorPlugin").ConfigureAwait(false);
            var resultStr = runResult.OutputString;


            Console.WriteLine("翻译结果：" + resultStr);
            return resultStr;
        }
    }
}
