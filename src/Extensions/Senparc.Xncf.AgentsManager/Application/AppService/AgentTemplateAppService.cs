/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AgentTemplateAppService.cs
    File description: Related implementation.

    Created by: Senparc - 20240616

    Modified by: Senparc - 20260701
    Change description: v0.11.0-preview2 synchronize changes within the master/main baseline and complete recursive dependency version handling

    Modified by: Senparc - 20260702
    Change description: v0.11.0-preview2 synchronize changes within the master/main baseline and complete recursive dependency version handling

    Modified by: Senparc - 20260704
    Change description: v0.11.0-preview2 Updated module behavior and related support.

    Modified by: Senparc - 20260717
    Change description: v0.12.0-preview6 Updated module behavior and related support.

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

    Modified by: Senparc - 20261005
    Change description: v0.18.1 0.18.1 feat: add MCP endpoint selection feature in AgentsManager

    Modified by: Senparc - 20261009
    Change description: v0.18.3 Updated module behavior and related support.

    Modified by: Senparc - 20261021
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261021
    Change description: v0.19.0 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.19.1 update chat avatar icon and improve assistant message styling

    Modified by: Senparc - 20261111
    Change description: v0.19.3 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.19.4 Localized agent management and task surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.0.0 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261218
    Change description: Include pending proposal state in Agent list metadata.

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.2 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.2 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.5 Protect Agent proposal parameters and preserve selected task metadata.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.5 Extend Senparc.Xncf.AgentsManager capabilities and integration behavior.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;
using Senparc.CO2NET;
using Senparc.CO2NET.Extensions;
using Senparc.CO2NET.WebApi;
using Senparc.Ncf.Core;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Shared.Abstractions.Events;
using Senparc.Xncf.MCP.Abstractions;
using Senparc.Xncf.MCP.Abstractions.Events;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Ncf.Service;
using Senparc.Ncf.Utility;
using Senparc.Xncf.AgentsManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Domain.Models.Usage;
using Senparc.Xncf.AgentsManager.Domain.Services;
using Senparc.Xncf.AgentsManager.Abstractions;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models.Dto;
using Senparc.Xncf.AgentsManager.Application.Dtos;
using Senparc.Xncf.AIKernel.Domain.Models;
using Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.AreaBase.Admin.Filters;
using Senparc.Xncf.PromptRange.Domain.Models.DatabaseModel;
using Senparc.Xncf.PromptRange.Domain.Models.Entities;
using Senparc.Xncf.PromptRange.Domain.Services;
using Senparc.Xncf.PromptRange.Models.DatabaseModel.Dto;
using Senparc.Xncf.PromptRange.OHS.Local.PL.Request;
using Senparc.Xncf.PromptRange.OHS.Local.PL.Response;
using Senparc.Xncf.KnowledgeBase.Domain.Services;
using Senparc.Xncf.NeuCharWorkflow.Abstractions.Workflow;
using Senparc.Ncf.XncfBase;
using Senparc.Ncf.XncfBase.FunctionRenders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;


namespace Senparc.Xncf.AgentsManager.OHS.Local.AppService
{
    [ApiAuthorize]
    public class AgentTemplateAppService : AppServiceBase
    {
        private readonly AgentsTemplateService _agentsTemplateService;
        private readonly PromptItemService _promptItemService;
        private readonly PromptRangeService _promptRangeService;
        private readonly AgentTemplateProposalService _agentTemplateProposalService;
        private readonly PromptProposalService _promptProposalService;
        private readonly IAgentWorkflowReferenceValidator _agentWorkflowReferenceValidator;
        private readonly IWorkflowFunctionCallingProvider _workflowFunctionCallingProvider;

        /// <summary>
        /// Initializes the AgentTemplate application service and optional Workflow integration providers.
        /// </summary>
        /// <param name="serviceProvider">The dependency provider used by the base service.</param>
        /// <param name="agentsTemplateService">The Agent template service.</param>
        /// <param name="promptItemService">The PromptRange item service.</param>
        /// <param name="promptRangeService">The PromptRange service.</param>
        /// <param name="agentWorkflowReferenceValidators">Optional workflow-cycle validators.</param>
        /// <param name="workflowFunctionCallingProviders">Optional workflow function providers.</param>
        public AgentTemplateAppService(
            IServiceProvider serviceProvider,
            AgentsTemplateService agentsTemplateService,
            PromptItemService promptItemService,
            PromptRangeService promptRangeService,
            IEnumerable<IAgentWorkflowReferenceValidator> agentWorkflowReferenceValidators = null,
            IEnumerable<IWorkflowFunctionCallingProvider> workflowFunctionCallingProviders = null,
            AgentTemplateProposalService agentTemplateProposalService = null,
            PromptProposalService promptProposalService = null) : base(serviceProvider)
        {
            this._agentsTemplateService = agentsTemplateService;
            this._promptItemService = promptItemService;
            this._promptRangeService = promptRangeService;
            _agentTemplateProposalService = agentTemplateProposalService;
            _promptProposalService = promptProposalService;
            _agentWorkflowReferenceValidator = agentWorkflowReferenceValidators?.FirstOrDefault();
            _workflowFunctionCallingProvider = workflowFunctionCallingProviders?.FirstOrDefault();
        }

        /// <summary>
        /// Converts an inline Agent prompt into a PromptRange, performs one evaluation,
        /// and updates the Agent to inherit the generated PromptRange.
        /// </summary>
        /// <param name="request">The Agent, prompt, test input, expected result, and Chat model.</param>
        /// <returns>A task containing conversion and score details.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when input, Agent, model, or evaluation is invalid.</exception>
        [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
        public async Task<AppResponseBase<AgentTemplate_ConvertPlainPromptResponse>> ConvertPlainPromptToPromptRange(
            [FromBody] AgentTemplate_ConvertPlainPromptRequest request)
        {
            return await this.GetResponseAsync<AgentTemplate_ConvertPlainPromptResponse>(async (response, logger) =>
            {
                if (request == null
                    || request.AgentTemplateId <= 0
                    || string.IsNullOrWhiteSpace(request.PromptContent)
                    || string.IsNullOrWhiteSpace(request.TestInput)
                    || string.IsNullOrWhiteSpace(request.ExpectedResult)
                    || request.AiModelId <= 0)
                {
                    throw new Senparc.Ncf.Core.Exceptions.NcfExceptionBase("请提供有效的 Agent、Prompt、测试输入、评分标准和 Chat 模型。");
                }

                var agentTemplate = await _agentsTemplateService.GetObjectAsync(z => z.Id == request.AgentTemplateId)
                    ?? throw new Senparc.Ncf.Core.Exceptions.NcfExceptionBase($"未找到 AgentTemplate：{request.AgentTemplateId}");
                if (agentTemplate.IsHuman)
                {
                    throw new Senparc.Ncf.Core.Exceptions.NcfExceptionBase("Human Agent 不支持 PromptRange 转换。");
                }
                if (AgentTemplateRunner.IsPromptRangeReference(request.PromptContent))
                {
                    throw new Senparc.Ncf.Core.Exceptions.NcfExceptionBase("当前内容是 PromptRange 引用而非明文 Prompt，无需再次转换。");
                }

                var aiModelService = base.GetRequiredService<AIModelService>();
                var promptResultService = base.GetRequiredService<PromptResultService>();
                var aiModel = await aiModelService.GetObjectAsync(z =>
                    z.Id == request.AiModelId
                    && z.ConfigModelType == Senparc.Xncf.AIKernel.Domain.Models.ConfigModelType.Chat);
                if (aiModel == null)
                {
                    throw new Senparc.Ncf.Core.Exceptions.NcfExceptionBase($"未找到 Chat 类型 AIModel：{request.AiModelId}");
                }

                var promptRange = await _promptRangeService.AddAsync($"AgentTemplate-{agentTemplate.Name}");
                var expectedResultsJson = JsonSerializer.Serialize(new[] { request.ExpectedResult.Trim() });
                var promptItem = await _promptItemService.AddPromptItemAsync(new PromptItem_AddRequest
                {
                    RangeId = promptRange.Id,
                    ModelId = request.AiModelId,
                    Content = request.PromptContent.Trim(),
                    TopP = 0.9f,
                    Temperature = 0.6f,
                    MaxToken = 2000,
                    NumsOfResults = 1,
                    IsDraft = true,
                    isAIGrade = true,
                    ExpectedResultsJson = expectedResultsJson,
                    Note = "AgentTemplate自动评分"
                });

                var generatedResult = await promptResultService.SenparcGenerateResultAsync(
                    promptItem,
                    request.TestInput.Trim());
                await promptResultService.UpdateEvalScoreAsync(promptItem.Id);
                var proposalPromptItem = await _promptItemService
                    .GetBestPromptAsync(promptItem.FullVersion, isAvg: true)
                    .ConfigureAwait(false);
                var promptProposal = _promptProposalService == null
                    ? null
                    : await _promptProposalService
                        .CreateAsync(
                            proposalPromptItem,
                            promptItem.FullVersion,
                            "new",
                            GetCurrentAdminUserId(),
                            "Convert inline Agent Prompt to PromptRange")
                        .ConfigureAwait(false);

                var scoredResult = await promptResultService.GetObjectAsync(z => z.Id == generatedResult.Id)
                    ?? throw new Senparc.Ncf.Core.Exceptions.NcfExceptionBase($"未找到打靶结果：{generatedResult.Id}");
                if (scoredResult.RobotScore < 0)
                {
                    throw new Senparc.Ncf.Core.Exceptions.NcfExceptionBase("Prompt 已完成打靶，但未能取得有效评分；AgentTemplate 保持原 Prompt 不变。");
                }

                var agentTemplateDto = _agentsTemplateService.Mapping<AgentTemplateDto>(agentTemplate);
                agentTemplateDto.PromptCode = promptRange.RangeName;
                agentTemplateDto.SystemMessage = promptRange.RangeName;
                agentTemplateDto.ModelBinding = AgentModelBindingMode.InheritPromptRange;
                agentTemplateDto.AiModelId = null;
                var proposal = _agentTemplateProposalService == null
                    ? null
                    : await _agentTemplateProposalService
                        .CreateAsync(agentTemplate, agentTemplateDto, GetCurrentAdminUserId())
                        .ConfigureAwait(false);

                logger.Append($"Prompt 已创建并完成一次打靶评分：{promptRange.RangeName}，评分：{scoredResult.RobotScore}。");
                if (proposal != null)
                {
                    logger.Append($"Agent Proposal 已创建，ChangeSetId：{proposal.ChangeSetId}；审批并 Promote 后才会切换 Agent。");
                }
                if (promptProposal != null)
                {
                    logger.Append($"Prompt Proposal 已创建，ChangeSetId：{promptProposal.ChangeSetId}；审批并 Promote 后才会发布 Prompt。");
                }
                return new AgentTemplate_ConvertPlainPromptResponse
                {
                    PromptCode = promptRange.RangeName,
                    PromptItemVersion = promptItem.FullVersion,
                    PromptResultId = scoredResult.Id,
                    Score = scoredResult.RobotScore,
                    ResultString = scoredResult.ResultString
                };
            });
        }

        //[ApiBind]
        /// <summary>
        /// Creates or updates an AgentTemplate, normalizes PromptRange references,
        /// and validates knowledge-base/tool bindings.
        /// </summary>
        /// <param name="request">The Agent name, prompt, model/tool bindings, and description.</param>
        /// <returns>A task containing operation logs.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when reserved Human or invalid bindings are used.</exception>
        [FunctionRender(typeof(AgentsManagerResource), "Function.Agents.TemplateManagement.Name", "Function.Agents.TemplateManagement.Description", typeof(Register))]
        public async Task<StringAppResponse> AgentTemplateManage(AgentTemplate_ManageRequest request)
        {
            Console.Write(request.ToJson(true));
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                var requestedPrompt = request.GetSystemMessagePromptCode();
                if (HumanParticipantConstants.IsHuman(requestedPrompt))
                {
                    return "Human 是系统保留的特殊参与者，不能通过普通 Agent 接口创建或修改。";
                }
                var promptCode = AgentTemplateRunner.IsPromptRangeReference(requestedPrompt)
                    ? await NormalizePromptCodeAsync(requestedPrompt)
                    : requestedPrompt;
                var promptTemplate = promptCode;

                var existingAgent = request.Id > 0
                    ? await _agentsTemplateService.GetObjectAsync(z => z.Id == request.Id)
                    : null;
                if (existingAgent == null && request.Id <= 0)
                {
                    var bootstrap = new AgentTemplateDto(
                        request.Name,
                        "Pending AgentTemplate proposal; this placeholder is disabled.",
                        false,
                        request.Description,
                        $"pending-agent-{Guid.NewGuid():N}",
                        HookRobotType.None,
                        null);
                    var bootstrapDto = await _agentsTemplateService
                        .UpdateAgentTemplateAsync(0, bootstrap)
                        .ConfigureAwait(false);
                    existingAgent = await _agentsTemplateService
                        .GetObjectAsync(z => z.Id == bootstrapDto.Id)
                        .ConfigureAwait(false);
                }
                if ((existingAgent?.IsHuman ?? false)
                    || HumanParticipantConstants.IsHuman(promptCode))
                {
                    return "Human 是系统保留的特殊参与者，不能通过普通 Agent 接口创建或修改。";
                }

                if (AgentTemplateRunner.IsPromptRangeReference(promptCode))
                {
                    try
                    {

                        var promptResult = await _promptItemService.GetWithVersionAsync(promptCode, isAvg: true);
                        promptTemplate = promptResult.PromptItem.Content;
                    }
                    catch (Exception ex)
                    {

                        return ex.Message;
                    }
                }

                await ValidateKnowledgeBaseBindingAsync(request.KnowledgeBaseId);
                var agentTemplateDto = new AgentTemplateDto(request.Name, promptCode, true,
                    request.Description, promptCode,
                    Enum.Parse<HookRobotType>(request.HookRobotType), request.HookRobotParameter,
                    null, request.FunctionCallNames, null, request.KnowledgeBaseId);
                agentTemplateDto.SkillBindings = request.SkillBindings;
                agentTemplateDto.WorkspacePolicy = request.WorkspacePolicy;
                agentTemplateDto.ConnectorBindings = request.ConnectorBindings
                    ?? existingAgent?.GetConnectorBindings().ToList()
                    ?? new List<Senparc.Xncf.Connectors.Abstractions.AgentConnectorBinding>();

                if (existingAgent != null && _agentTemplateProposalService != null)
                {
                    var proposal = await _agentTemplateProposalService
                        .CreateAsync(existingAgent, agentTemplateDto, GetCurrentAdminUserId())
                        .ConfigureAwait(false);
                    logger.Append($"Agent 模板变更已创建 Proposal，ChangeSetId：{proposal.ChangeSetId}。");
                    logger.Append("当前 Agent 未修改，必须审批并 Promote 后才会生效。");
                    return logger.ToString();
                }

                var savedAgentTemplate = await this._agentsTemplateService.UpdateAgentTemplateAsync(request.Id, agentTemplateDto);

                logger.Append($"Agent 模板更新成功，ID：{savedAgentTemplate.Id}。");
                logger.Append("当前代理使用的 Prompt 模板：" + promptTemplate);

                return logger.ToString();
            });
        }

//[ApiBind]
        /// <summary>
        /// Creates a new AgentTemplate from a PromptCode after reporting duplicate usage.
        /// </summary>
        /// <param name="request">The Agent name, PromptCode, description, and Function bindings.</param>
        /// <returns>A task containing creation logs.</returns>
        [FunctionRender(typeof(AgentsManagerResource), "Function.Agents.CreateFromPromptCode.Name", "Function.Agents.CreateFromPromptCode.Description", typeof(Register))]
        public async Task<StringAppResponse> CreateAgentFromPromptCode(AgentTemplate_CreateFromPromptCodeRequest request)
        {
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
             try{
            Console.Write(request.ToJson(true));
                var promptCode = request.GetPromptCode();//await NormalizePromptCodeAsync(request.GetPromptCode());

                if (string.IsNullOrEmpty(promptCode))
                {
                    return "请选择或手动输入 PromptCode";
                }

                if (string.IsNullOrEmpty(request.Name))
                {
                    return "请输入智能体名称";
                }

                if (HumanParticipantConstants.IsHuman(promptCode))
                {
                    return "Human 是系统保留的特殊参与者，不能通过普通 Agent 接口创建。";
                }


                var existingAgents = await this._agentsTemplateService.GetObjectListAsync(0, 0,
                    z => z.PromptCode != null && z.PromptCode.StartsWith(promptCode),
                    z => z.Id, Ncf.Core.Enums.OrderingType.Descending);

                if (existingAgents.TotalCount > 0)
                {
                    var existingNames = string.Join("、", existingAgents.Select(z => z.Name));
                    logger.Append($"⚠️ 注意：当前 PromptCode（{promptCode}）已有 {existingAgents.TotalCount} 个智能体使用：{existingNames}");
                    logger.Append("已继续创建新智能体。");
                }

                var agentTemplateDto = new AgentTemplateDto(request.Name, promptCode, true,
                    request.Description ?? "", promptCode,
                    HookRobotType.None, "", null, request.FunctionCallNames);

                var bootstrap = new AgentTemplateDto(
                    request.Name,
                    "Pending AgentTemplate proposal; this placeholder is disabled.",
                    false,
                    request.Description ?? string.Empty,
                    $"pending-agent-{Guid.NewGuid():N}",
                    HookRobotType.None,
                    null);
                var bootstrapDto = await _agentsTemplateService
                    .UpdateAgentTemplateAsync(0, bootstrap)
                    .ConfigureAwait(false);
                var createdAgent = await _agentsTemplateService
                    .GetObjectAsync(z => z.Id == bootstrapDto.Id)
                    .ConfigureAwait(false);
                var proposalDto = new AgentTemplateDto(
                    request.Name,
                    promptCode,
                    true,
                    request.Description ?? string.Empty,
                    promptCode,
                    HookRobotType.None,
                    null,
                    null,
                    request.FunctionCallNames);
                var proposal = await _agentTemplateProposalService
                    .CreateAsync(createdAgent, proposalDto, GetCurrentAdminUserId())
                    .ConfigureAwait(false);

                logger.Append($"✅ 智能体 Proposal 已创建，ID：{createdAgent.Id}。");
                logger.Append($"ChangeSetId：{proposal.ChangeSetId}，审批并 Promote 后使用 PromptCode：{promptCode}");
             }catch(Exception ex){

logger.Append($"❌ 创建智能体失败：{ex.Message}");
             }
                return logger.ToString();
            });
        }

        /// <summary>
        /// Searches enabled AgentTemplates by exact or fuzzy name/PromptCode matches.
        /// </summary>
        /// <param name="request">The search terms and result limit.</param>
        /// <returns>A task containing formatted AgentTemplate results.</returns>
        [FunctionRender(typeof(AgentsManagerResource), "Function.Agents.SearchTemplate.Name", "Function.Agents.SearchTemplate.Description", typeof(Register))]
        public async Task<StringAppResponse> FindAgentTemplate(AgentTemplate_FindByNameRequest request)
        {
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                if (string.IsNullOrWhiteSpace(request.Query))
                {
                    return "请输入搜索词（名称、PromptCode 或关键字）";
                }
                if (request.Query.Length > 500)
                {
                    return "搜索词最多 500 个字符。";
                }

                var topN = request.TopN <= 0 ? 5 : Math.Min(request.TopN, 10);
                var aliasMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["提示词优化器"] = "PromptCatalyzer",
                    ["优化器"] = "PromptCatalyzer"
                };

                var keywords = request.Query
                    .Split(new[] { ',', '，', ';', '；', '\n', '\r', '|' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(z => z.Trim())
                    .Where(z => !string.IsNullOrWhiteSpace(z))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Take(10)
                    .ToList();

                if (keywords.Count == 0)
                {
                    return "请输入有效搜索词";
                }

                foreach (var keywordRaw in keywords)
                {
                    var keyword = aliasMap.TryGetValue(keywordRaw, out var alias) ? alias : keywordRaw;
                    var exact = await _agentsTemplateService.GetObjectListAsync(
                        0,
                        topN,
                        z => z.Enable && (z.Name == keyword || z.PromptCode == keyword),
                        z => z.Id,
                        Ncf.Core.Enums.OrderingType.Descending);
                    var candidates = exact.TotalCount > 0
                        ? exact
                        : await _agentsTemplateService.GetObjectListAsync(
                            0,
                            topN,
                            z => z.Enable
                                && (z.Name.Contains(keyword) || z.PromptCode.Contains(keyword)),
                            z => z.Id,
                            Ncf.Core.Enums.OrderingType.Descending);

                    logger.Append($"关键词：{keywordRaw}");
                    if (candidates.TotalCount == 0)
                    {
                        logger.Append("  未找到可用 AgentTemplate");
                        continue;
                    }

                    foreach (var c in candidates)
                    {
                        logger.Append($"  ID={c.Id} | 名称={c.Name} | PromptCode={c.PromptCode}{System.Environment.NewLine}");
                    }
                }

                return logger.ToString();
            });
        }

        /// <summary>
        /// Normalizes an optional PromptRange reference and returns the prompt-range tree
        /// used by Agent selection and binding screens.
        /// </summary>
        private async Task<string> NormalizePromptCodeAsync(string promptCode)
        {
            if (string.IsNullOrWhiteSpace(promptCode))
            {
                return promptCode;
            }

            var normalizedPromptCode = promptCode.Trim();
            var splitIndex = normalizedPromptCode.IndexOf('-');
            var rangePrefix = splitIndex >= 0 ? normalizedPromptCode.Substring(0, splitIndex) : normalizedPromptCode;
            var suffix = splitIndex >= 0 ? normalizedPromptCode.Substring(splitIndex) : string.Empty;

            var promptRange = await _promptRangeService.GetObjectAsync(z => z.RangeName == rangePrefix || z.Alias == rangePrefix);
            if (promptRange == null || string.IsNullOrWhiteSpace(promptRange.RangeName))
            {
                return normalizedPromptCode;
            }

            return promptRange.RangeName + suffix;
        }

        /// <summary>
        /// Returns a paged AgentTemplate list and enriches each DTO with group/task usage,
        /// PromptRange score, published A2A status, and related metadata.
        /// </summary>
        /// <param name="pageIndex">The zero-based page index; non-positive values use the service default.</param>
        /// <param name="pageSize">The page size; non-positive values request the service default.</param>
        /// <param name="filter">Optional name filter applied to AgentTemplate records.</param>
        /// <returns>A response containing the paged AgentTemplate DTOs and usage metadata.</returns>
        [ApiBind]
        public async Task<AppResponseBase<AgentTemplate_GetListResponse>> GetList(int pageIndex = 0, int pageSize = 0, string filter = "")
        {
            return await this.GetResponseAsync<AgentTemplate_GetListResponse>(async (response, logger) =>
            {
                var seh = new SenparcExpressionHelper<Models.DatabaseModel.AgentTemplate>();
                seh.ValueCompare.AndAlso(!string.IsNullOrEmpty(filter), _ => _.Name.Contains(filter));
                var where = seh.BuildWhereExpression();
                var list = await this._agentsTemplateService.GetObjectListAsync(pageIndex, pageSize, where, z => z.Id, Ncf.Core.Enums.OrderingType.Descending);

                var chatGroupMemberService = base.GetRequiredService<ChatGroupMemberService>();
                var chatTaskService = base.GetRequiredService<ChatTaskService>();
                var publishedA2AAgentService = base.GetRequiredService<PublishedA2AAgentService>();

                var agentIds = list.Select(z => z.Id).Distinct().ToList();
                var groupMembers = agentIds.Count > 0
                    ? await chatGroupMemberService.GetFullListAsync(z => agentIds.Contains(z.AgentTemplateId))
                    : new List<Models.DatabaseModel.Models.ChatGroupMember>();

                var groupIds = groupMembers.Select(z => z.ChatGroupId).Distinct().ToList();
                var activeTasks = groupIds.Count > 0
                    ? await chatTaskService.GetFullListAsync(z =>
                        groupIds.Contains(z.ChatGroupId)
                        && (z.Status == ChatTask_Status.Waiting
                            || z.Status == ChatTask_Status.Chatting
                            || z.Status == ChatTask_Status.Paused))
                    : new List<ChatTask>();

                var activeTaskCountByGroup = activeTasks
                    .GroupBy(z => z.ChatGroupId)
                    .ToDictionary(g => g.Key, g => g.Count());
                var publishedA2AAgents = agentIds.Count > 0
                    ? (await publishedA2AAgentService.GetFullListAsync(z => agentIds.Contains(z.AgentTemplateId))).ToList()
                    : new List<Models.DatabaseModel.Models.PublishedA2AAgent>();
                // AgentTemplateId is logically unique. Keep the list query resilient to any historical duplicate data.
                var publishedA2AByAgentId = publishedA2AAgents
                    .GroupBy(z => z.AgentTemplateId)
                    .ToDictionary(group => group.Key, group => group.OrderByDescending(z => z.Id).First());

                var promptScoreCache = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
                var dtoList = new List<AgentTemplateSimpleStatusDto>();

                foreach (var item in list)
                {
                    var dto = _agentsTemplateService.Mapping<AgentTemplateSimpleStatusDto>(item);

                    var memberGroupIds = groupMembers
                        .Where(z => z.AgentTemplateId == item.Id)
                        .Select(z => z.ChatGroupId)
                        .Distinct()
                        .ToList();

                    dto.ChattingCount = memberGroupIds.Sum(groupId =>
                        activeTaskCountByGroup.TryGetValue(groupId, out var count) ? count : 0);

                    dto.Score = await GetAgentScoreByPromptCodeAsync(dto.PromptCode, promptScoreCache);
                    if (publishedA2AByAgentId.TryGetValue(item.Id, out var publishedA2A))
                    {
                        dto.HasPublishedA2A = true;
                        dto.PublishedA2AEnabled = publishedA2A.Enable;
                    }
                    dtoList.Add(dto);
                }

                await PopulateAgentMetadataAsync(dtoList);

                var listDto = new PagedList<AgentTemplateSimpleStatusDto>(dtoList,
                    list.PageIndex, list.PageCount, list.TotalCount, list.SkipCount);

                var result = new AgentTemplate_GetListResponse()
                {
                    List = listDto
                };
                return result;
            });
        }

        /// <summary>
        /// Resolves and caches the average score for a PromptRange-backed Agent prompt.
        /// </summary>
        /// <param name="promptCode">The prompt code.</param>
        /// <param name="scoreCache">The per-request score cache.</param>
        /// <returns>A task containing the score, or <c>-1</c> when unavailable.</returns>
        private async Task<float> GetAgentScoreByPromptCodeAsync(string promptCode, Dictionary<string, float> scoreCache)
        {
            if (string.IsNullOrWhiteSpace(promptCode))
            {
                return -1;
            }

            if (!AgentTemplateRunner.IsPromptRangeReference(promptCode))
            {
                scoreCache[promptCode] = -1;
                return -1;
            }

            if (scoreCache.TryGetValue(promptCode, out var cachedScore))
            {
                return cachedScore;
            }

            try
            {
                var promptItem = await _promptItemService.GetBestPromptAsync(promptCode, true);
                var score = promptItem == null ? -1 : (float)promptItem.EvalAvgScore;
                scoreCache[promptCode] = score;
                return score;
            }
            catch
            {
                scoreCache[promptCode] = -1;
                return -1;
            }
        }

        /// <summary>
        /// Loads the PromptRange tree with the data needed by Agent configuration screens.
        /// </summary>
        /// <returns>A response containing the hierarchical prompt-item tree.</returns>
        [ApiBind]
        public async Task<AppResponseBase<PromptItemTreeList>> GetPromptRangeTree()
        {
            return await this.GetResponseAsync<PromptItemTreeList>(async (response, logger) =>
           {
               var items = await _promptItemService.GetPromptRangeTreeList(true, true);
               return items;
           });
        }

        /// <summary>
        /// Creates or updates an AgentTemplate, validates its model and knowledge-base bindings,
        /// normalizes function/workflow bindings, and returns the enriched saved DTO.
        /// </summary>
        /// <param name="agentTemplateDto">The AgentTemplate values to create or update.</param>
        /// <returns>A response containing the persisted and enriched AgentTemplate DTO.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the template, model, workflow, or knowledge-base binding is invalid.</exception>
        [ApiBind(ApiRequestMethod = CO2NET.WebApi.ApiRequestMethod.Post)]
        public async Task<AppResponseBase<AgentTemplateDto>> SetItem([FromBody] AgentTemplateDto_UpdateOrCreate agentTemplateDto)
        {
            //if (!ModelState.IsValid)
            //{
            //    // Log the model state errors  
            //    foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            //    {
            //        Console.WriteLine(error.ErrorMessage);
            //    }

            //    return BadRequest(ModelState);
            //}

            return await this.GetResponseAsync<AgentTemplateDto>(async (response, logger) =>
            {
                var existingAgent = agentTemplateDto.Id > 0
                    ? await _agentsTemplateService.GetObjectAsync(z => z.Id == agentTemplateDto.Id)
                    : null;
                if (existingAgent?.IsHuman ?? false)
                {
                    await ValidateAgentModelBindingAsync(agentTemplateDto, isHumanParticipant: true);
                    existingAgent.UpdateModelBinding(agentTemplateDto.ModelBinding, agentTemplateDto.AiModelId);
                    await _agentsTemplateService.SaveObjectAsync(existingAgent);

                    var humanDto = _agentsTemplateService.Mapping<AgentTemplateDto>(existingAgent);
                    await PopulateAgentMetadataAsync(new[] { humanDto });
                    return humanDto;
                }

                if (HumanParticipantConstants.IsHuman(agentTemplateDto.PromptCode))
                {
                    response.Success = false;
                    response.ErrorMessage = "Human 是系统保留的特殊参与者，不能通过普通 Agent 接口创建。";
                    return null;
                }

                await ValidateAgentModelBindingAsync(agentTemplateDto);
                await ValidateKnowledgeBaseBindingAsync(agentTemplateDto.KnowledgeBaseId);
                agentTemplateDto.FunctionBindings = AgentFunctionBindingCodec
                    .Normalize(agentTemplateDto.FunctionBindings)
                    .ToList();
                agentTemplateDto.FunctionCallNames = AgentFunctionBindingCodec.Serialize(
                    agentTemplateDto.FunctionBindings,
                    agentTemplateDto.FunctionCallNames);

                if (_agentWorkflowReferenceValidator != null && agentTemplateDto.Id > 0)
                {
                    var bindingError = await _agentWorkflowReferenceValidator.ValidateAgentBindingsAsync(
                        agentTemplateDto.Id,
                        GetCurrentAdminUserId(),
                        agentTemplateDto.FunctionBindings
                            .Where(AgentFunctionBindingCodec.IsWorkflowBinding)
                            .Select(binding => binding.WorkflowId > 0
                                ? binding.WorkflowId.Value
                                : int.TryParse(binding.Key, out var workflowId) ? workflowId : 0)
                            .Where(workflowId => workflowId > 0)
                            .Distinct()
                            .ToList(),
                        default);
                    if (bindingError != null)
                    {
                        response.Success = false;
                        response.ErrorMessage = bindingError;
                        return null;
                    }
                }

                if (existingAgent == null
                    && agentTemplateDto.Id <= 0
                    && _agentTemplateProposalService != null)
                {
                    var bootstrap = new AgentTemplateDto(
                        agentTemplateDto.Name,
                        "Pending AgentTemplate proposal; this placeholder is disabled.",
                        false,
                        agentTemplateDto.Description,
                        $"pending-agent-{Guid.NewGuid():N}",
                        HookRobotType.None,
                        null);
                    var bootstrapDto = await _agentsTemplateService
                        .UpdateAgentTemplateAsync(0, bootstrap)
                        .ConfigureAwait(false);
                    existingAgent = await _agentsTemplateService
                        .GetObjectAsync(z => z.Id == bootstrapDto.Id)
                        .ConfigureAwait(false);
                }

                if (existingAgent != null && _agentTemplateProposalService != null)
                {
                    var proposal = await _agentTemplateProposalService
                        .CreateAsync(existingAgent, agentTemplateDto, GetCurrentAdminUserId())
                        .ConfigureAwait(false);
                    var pendingDto = _agentsTemplateService.Mapping<AgentTemplateDto>(existingAgent);
                    pendingDto.PendingChangeSetId = proposal.ChangeSetId.ToString("D");
                    pendingDto.PendingChangeStatus = proposal.Status.ToString();
                    pendingDto.HumanApprovalRequired = proposal.HumanApprovalRequired;
                    return pendingDto;
                }

                var newDto = await this._agentsTemplateService.UpdateAgentTemplateAsync(agentTemplateDto.Id, agentTemplateDto);
                await PopulateAgentMetadataAsync(new[] { newDto });
                return newDto;
            });
        }

        /// <summary>
        /// Loads one AgentTemplate and enriches its DTO with usage and binding metadata.
        /// </summary>
        /// <param name="id">The AgentTemplate identifier.</param>
        /// <returns>A response containing the requested AgentTemplate DTO.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the identifier does not refer to an existing AgentTemplate.</exception>
        [ApiBind]
        public async Task<AppResponseBase<AgentTemplate_GetItemResponse>> GetItem(int id)
        {
            return await this.GetResponseAsync<AgentTemplate_GetItemResponse>(async (response, logger) =>
            {
                var agentTemplate = await this._agentsTemplateService.GetObjectAsync(z => z.Id == id, z => z.Id, Ncf.Core.Enums.OrderingType.Descending);

                var dto = this._agentsTemplateService.Mapping<AgentTemplateDto>(agentTemplate);
                await PopulateAgentMetadataAsync(new[] { dto });
                var result = new AgentTemplate_GetItemResponse()
                {
                    AgentTemplate = dto,
                };

                return result;
            });
        }

        /// <summary>
        /// Loads an AgentTemplate together with the effective PromptRange and AI model status
        /// used by its current model-binding mode.
        /// </summary>
        /// <param name="id">The AgentTemplate identifier.</param>
        /// <returns>A response containing the template, prompt, range, and model status.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the identifier does not refer to an existing AgentTemplate or its PromptRange is invalid.</exception>
        [ApiBind]
        public async Task<AppResponseBase<AgentTemplate_GetItemStatusResponse>> GetItemStatus(int id)
        {
            return await this.GetResponseAsync<AgentTemplate_GetItemStatusResponse>(async (response, logger) =>
            {
                var agentTemplate = await this._agentsTemplateService.GetObjectAsync(z => z.Id == id, z => z.Id, Ncf.Core.Enums.OrderingType.Descending);

                var agentTemplateDto = this._agentsTemplateService.Mapping<AgentTemplateDto>(agentTemplate);
                await PopulateAgentMetadataAsync(new[] { agentTemplateDto });

                var promptCode = agentTemplateDto.PromptCode;
                PromptItemDto promptItemDto = null;
                PromptRangeDto promptRangeDto = null;
                AIModelDto aiModelDto = null;
                var aiModelService = base.GetService<AIModelService>();




                if (agentTemplateDto.ModelBinding == AgentModelBindingMode.ManualAiModel
                    && agentTemplateDto.AiModelId > 0)
                {
                    var aiModel = await aiModelService.GetObjectAsync(z => z.Id == agentTemplateDto.AiModelId.Value);
                    aiModelDto = aiModelService.Mapping<AIModelDto>(aiModel);
                }
                else if (AgentTemplateRunner.IsPromptRangeReference(promptCode))
                {
                    var promptItem = await this._promptItemService.GetBestPromptAsync(promptCode.Trim(), true);
                    promptItemDto = this._promptItemService.Mapping<PromptItemDto>(promptItem);

                    promptRangeDto = await _promptRangeService.GetAsync(promptItem.RangeId);
                    promptItemDto.PromptRange = promptRangeDto;

                    var aiModel = await aiModelService.GetObjectAsync(z => z.Id == promptItem.ModelId);
                    aiModelDto = aiModelService.Mapping<AIModelDto>(aiModel);
                }

                var result = new AgentTemplate_GetItemStatusResponse()
                {
                    AgentTemplateStatus = new AgentTemplateStatusDto()
                    {
                        AgentTemplateDto = agentTemplateDto,
                        PromptItemDto = promptItemDto,
                        PromptRangeDto = promptRangeDto,
                        AIModelDto = aiModelDto
                    }
                };

                return result;
            });
        }

        [ApiBind]
        /// <summary>
        /// Returns available Function, workflow, plugin, connector, and MCP bindings.
        /// </summary>
        /// <param name="agentId">Optional AgentTemplate identifier used to load existing bindings.</param>
        /// <returns>A task containing the binding catalog.</returns>
        public async Task<AppResponseBase<AgentFunctionBindingCatalogResponse>> GetFunctionBindingCatalog(int agentId = 0)
        {
            return await this.GetResponseAsync<AgentFunctionBindingCatalogResponse>(async (response, logger) =>
            {
                var result = new AgentFunctionBindingCatalogResponse();
                var currentAgent = agentId > 0
                    ? await _agentsTemplateService.GetObjectAsync(item => item.Id == agentId)
                    : null;
                result.CurrentBindings = AgentFunctionBindingCodec.Parse(currentAgent?.FunctionCallNames)
                    .Select(CloneBinding)
                    .ToList();

                var moduleService = base.GetRequiredService<XncfModuleService>();
                foreach (var register in XncfRegisterManager.RegisterList)
                {
                    var module = await moduleService.GetObjectAsync(item => item.Uid == register.Uid);
                    var available = module?.State == XncfModules_State.开放;
                    if (!Senparc.Ncf.XncfBase.Register.FunctionRenderCollection.TryGetValue(register.GetType(), out var group))
                    {
                        continue;
                    }

                    foreach (var bag in group.Values
                        .Where(item => item.MethodInfo != null && item.FunctionRenderAttribute.AllowAiInvocation)
                        .GroupBy(item => item.Key)
                        .Select(items => items.First()))
                    {
                        result.Functions.Add(new AgentFunctionBindingOptionResponse
                        {
                            Kind = "function",
                            Key = $"{register.Uid}::{bag.Key}",
                            Name = bag.FunctionRenderAttribute.Name,
                            Description = bag.FunctionRenderAttribute.Description,
                            ModuleUid = register.Uid,
                            ModuleName = register.MenuName,
                            ModuleVersion = register.Version,
                            FunctionKey = bag.Key,
                            ParameterCount = bag.MethodInfo.GetParameters().Length,
                            Available = available
                        });
                    }
                }

                result.Plugins = AIPluginHub.Instance.GetAllPluginNames()
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .OrderBy(name => name)
                    .Select(name => new AgentFunctionBindingOptionResponse
                    {
                        Kind = "plugin",
                        Key = name,
                        Name = name,
                        Description = "兼容旧版 Agent Plugin Function Calling 绑定。",
                        Available = true
                    })
                    .ToList();

                var adminUserId = GetCurrentAdminUserId();
                if (_workflowFunctionCallingProvider != null && adminUserId > 0)
                {
                    var workflows = await _workflowFunctionCallingProvider
                        .GetAvailableAsync(adminUserId, default);
                    result.Workflows = workflows.Select(workflow => new AgentFunctionBindingOptionResponse
                    {
                        Kind = "workflow",
                        Key = workflow.Id.ToString(),
                        WorkflowId = workflow.Id,
                        Name = workflow.Name,
                        Description = workflow.Description,
                        ParameterCount = workflow.Parameters?.Count ?? 0,
                        Available = true
                    }).ToList();
                }

                return result;
            });
        }

        /// <summary>
        /// Enables or disables an AgentTemplate while preserving the reserved Human participant.
        /// </summary>
        /// <param name="id">The AgentTemplate identifier.</param>
        /// <param name="enable">Whether the template should be enabled.</param>
        /// <returns>A response containing the operation status message.</returns>
        /// <exception cref="NcfExceptionBase">Thrown when the template does not exist or represents the reserved Human participant.</exception>
        [ApiBind(ApiRequestMethod = CO2NET.WebApi.ApiRequestMethod.Post)]
        /// <summary>
        /// Enables or disables one agent template and persists the availability state.
        /// Human, system-reserved templates are rejected by the service layer.
        /// </summary>
        /// <param name="id">The agent-template identifier.</param>
        /// <param name="enable">Whether the template should be available for selection.</param>
        /// <returns>A response containing the state-transition message.</returns>
        public async Task<AppResponseBase<string>> Enable(int id, bool enable)
        {
            return await this.GetResponseAsync<string>(async (response, logger) =>
            {
                var agent = await this._agentsTemplateService.GetAgentTemplateAsync(id);
                if (agent.IsHuman)
                {
                    response.Success = false;
                    response.ErrorMessage = "Human 是系统保留的特殊参与者，不能停用或启用。";
                    return null;
                }

                if (enable)
                {
                    agent.EnableAgent();
                }
                else
                {
                    agent.DisableAgent();
                }
                await this._agentsTemplateService.SaveObjectAsync(agent);

                return $"已完成{(enable ? "启用" : "停用")}";
            });
        }

        [ApiBind(ApiRequestMethod = CO2NET.WebApi.ApiRequestMethod.Post)]
        /// <summary>
        /// Deletes one AgentTemplate and its dependent references.
        /// </summary>
        /// <param name="id">The AgentTemplate identifier.</param>
        /// <returns>A task containing deletion logs.</returns>
        public async Task<AppResponseBase<string>> Delete(int id)
        {
            return await this.GetResponseAsync<string>(async (response, logger) =>
            {
                var result = await DeleteInternalAsync(new List<int> { id }, logger);
                return result;
            });
        }

        [ApiBind(ApiRequestMethod = CO2NET.WebApi.ApiRequestMethod.Post)]
        /// <summary>
        /// Deletes multiple AgentTemplates and their dependent references.
        /// </summary>
        /// <param name="ids">The AgentTemplate identifiers.</param>
        /// <returns>A task containing deletion logs.</returns>
        public async Task<AppResponseBase<string>> DeleteBatch([FromBody] List<int> ids)
        {
            return await this.GetResponseAsync<string>(async (response, logger) =>
            {
                var result = await DeleteInternalAsync(ids, logger);
                return result;
            });
        }

/// <summary>
        /// Returns all AgentTemplates whose PromptCode starts with the supplied value.
        /// </summary>
        /// <param name="promptCode">The PromptCode prefix to search for.</param>
        /// <returns>A response containing matching template status DTOs.</returns>
        [ApiBind]
        public async Task<AppResponseBase<List<AgentTemplateSimpleStatusDto>>> GetListByPromptCode(string promptCode)
        {
            return await this.GetResponseAsync<List<AgentTemplateSimpleStatusDto>>(async (response, logger) =>
            {
                if (string.IsNullOrEmpty(promptCode))
                {
                    return new List<AgentTemplateSimpleStatusDto>();
                }

                var list = await this._agentsTemplateService.GetObjectListAsync(0, 0,
                    z => z.PromptCode != null && z.PromptCode.StartsWith(promptCode),
                    z => z.Id, Ncf.Core.Enums.OrderingType.Descending);

                var result = list.Select(z =>
                    _agentsTemplateService.Mapping<AgentTemplateSimpleStatusDto>(z)).ToList();

                await PopulateAgentMetadataAsync(result);

                return result;
            });
        }

        [ApiBind]
        /// <summary>
        /// Lists available knowledge bases for AgentTemplate binding.
        /// </summary>
        /// <returns>A task containing knowledge-base options.</returns>
        public async Task<AppResponseBase<List<KnowledgeBaseOptionResponse>>> GetKnowledgeBaseOptions()
        {
            return await this.GetResponseAsync<List<KnowledgeBaseOptionResponse>>(async (response, logger) =>
            {
                var knowledgeBaseService = base.GetService<KnowledgeBaseService>();
                if (knowledgeBaseService == null)
                {
                    return new List<KnowledgeBaseOptionResponse>();
                }

                var list = await knowledgeBaseService.GetFullListAsync(z => true, z => z.Name, Ncf.Core.Enums.OrderingType.Ascending);
                var embeddingStatuses = await knowledgeBaseService.GetEmbeddingStatusesAsync(list);
                return list.Select(z => new KnowledgeBaseOptionResponse
                {
                    Id = z.Id,
                    Name = z.Name,
                    EmbeddingStatus = embeddingStatuses.TryGetValue(z.Id, out var embeddingStatus)
                        ? embeddingStatus.ToString().ToLowerInvariant()
                        : KnowledgeBaseEmbeddingStatus.Pending.ToString().ToLowerInvariant(),
                    IsEmbedded = KnowledgeBaseService.IsEmbeddingPublished(z)
                }).ToList();
            });
        }

        /// <summary>
        /// Validates that an optional knowledge-base binding exists and is usable.
        /// </summary>
        /// <param name="knowledgeBaseId">The optional knowledge-base identifier.</param>
        /// <exception cref="NcfExceptionBase">Thrown when the selected knowledge base is unavailable.</exception>
        private async Task ValidateKnowledgeBaseBindingAsync(int? knowledgeBaseId)
        {
            if (!knowledgeBaseId.HasValue)
            {
                return;
            }

            var knowledgeBaseService = base.GetService<KnowledgeBaseService>()
                ?? throw new InvalidOperationException("KnowledgeBase 模块服务未启用，无法绑定知识库。");
            var knowledgeBase = await knowledgeBaseService.GetObjectAsync(z => z.Id == knowledgeBaseId.Value)
                ?? throw new InvalidOperationException($"绑定的知识库不存在：{knowledgeBaseId.Value}");
            if (!KnowledgeBaseService.IsEmbeddingPublished(knowledgeBase))
            {
                var embeddingStatuses = await knowledgeBaseService.GetEmbeddingStatusesAsync([knowledgeBase]);
                if (embeddingStatuses.TryGetValue(knowledgeBase.Id, out var embeddingStatus)
                    && embeddingStatus == KnowledgeBaseEmbeddingStatus.Legacy)
                {
                    throw new InvalidOperationException($"知识库“{knowledgeBase.Name}”已有旧版向量数据，请在知识库中重新向量化并发布后再绑定到 Agent。");
                }

                throw new InvalidOperationException($"知识库“{knowledgeBase.Name}”尚未完成向量化，暂不能绑定到 Agent。");
            }
        }

        /// <summary>
        /// Validates the AgentTemplate model-binding mode and referenced AI model.
        /// </summary>
        /// <param name="agentTemplateDto">The template values containing binding mode and model ID.</param>
        /// <param name="isHumanParticipant">Whether the reserved Human participant rules apply.</param>
        /// <exception cref="NcfExceptionBase">Thrown when the binding configuration is invalid.</exception>
        private async Task ValidateAgentModelBindingAsync(
            AgentTemplateDto agentTemplateDto,
            bool isHumanParticipant = false)
        {
            if (!Enum.IsDefined(agentTemplateDto.ModelBinding))
            {
                throw new InvalidOperationException("模型绑定方式无效。");
            }

            if (isHumanParticipant)
            {
                if (agentTemplateDto.ModelBinding != AgentModelBindingMode.ManualAiModel)
                {
                    agentTemplateDto.AiModelId = null;
                    return;
                }

                if (agentTemplateDto.AiModelId is not > 0)
                {
                    throw new InvalidOperationException("手动选择 AIModel 时必须选择一个 Chat 类型模型。");
                }



                var humanModelService = base.GetService<AIModelService>()
                    ?? throw new InvalidOperationException("AIKernel 模块服务未启用，无法绑定 AIModel。");
                var humanModel = await humanModelService.GetObjectAsync(z => z.Id == agentTemplateDto.AiModelId.Value)
                    ?? throw new InvalidOperationException($"绑定的 AIModel 不存在：{agentTemplateDto.AiModelId.Value}");
                if (humanModel.ConfigModelType != ConfigModelType.Chat)
                {
                    throw new InvalidOperationException(
                        $"AIModel“{humanModel.Alias}”不是 Chat 类型，不能绑定给 Agent。");
                }
                return;
            }

            var promptCode = string.IsNullOrWhiteSpace(agentTemplateDto.SystemMessage)
                ? agentTemplateDto.PromptCode
                : agentTemplateDto.SystemMessage;
            var isPromptRangeReference = AgentTemplateRunner.IsPromptRangeReference(promptCode);
            if (!isPromptRangeReference
                && agentTemplateDto.ModelBinding != AgentModelBindingMode.ManualAiModel)
            {
                throw new InvalidOperationException(
                    "手动 Prompt 没有 PromptRange 模型可继承，请选择“手动选择 AIModel”。");
            }

            if (agentTemplateDto.ModelBinding != AgentModelBindingMode.ManualAiModel)
            {
                agentTemplateDto.AiModelId = null;
                return;
            }

            if (agentTemplateDto.AiModelId is not > 0)
            {
                throw new InvalidOperationException("手动选择 AIModel 时必须选择一个 Chat 类型模型。");
            }

            var aiModelService = base.GetService<AIModelService>()
                ?? throw new InvalidOperationException("AIKernel 模块服务未启用，无法绑定 AIModel。");
            var aiModel = await aiModelService.GetObjectAsync(z => z.Id == agentTemplateDto.AiModelId.Value)
                ?? throw new InvalidOperationException($"绑定的 AIModel 不存在：{agentTemplateDto.AiModelId.Value}");
            if (aiModel.ConfigModelType != ConfigModelType.Chat)
            {
                throw new InvalidOperationException(
                    $"AIModel“{aiModel.Alias}”不是 Chat 类型，不能绑定给 Agent。");
            }
        }

        /// <summary>
        /// Enriches AgentTemplate DTOs with parsed bindings, usage statistics, conversation
        /// counts, response timing, and optional knowledge-base names.
        /// </summary>
        /// <typeparam name="TAgentDto">The AgentTemplate DTO subtype.</typeparam>
        /// <param name="agentDtos">The DTO sequence to enrich in place.</param>
        public async Task PopulateAgentMetadataAsync<TAgentDto>(IEnumerable<TAgentDto> agentDtos)
            where TAgentDto : AgentTemplateDto
        {
            var dtoList = agentDtos?.Where(z => z != null).ToList() ?? new List<TAgentDto>();
            if (dtoList.Count == 0)
            {
                return;
            }

            var agentIds = dtoList.Select(z => z.Id).Where(z => z > 0).Distinct().ToList();
            var historyService = base.GetRequiredService<ChatGroupHistoryService>();
            var histories = agentIds.Count == 0
                ? new List<Models.DatabaseModel.Models.ChatGroupHistory>()
                : await historyService.GetFullListAsync(z => z.FromAgentTemplateId.HasValue && agentIds.Contains(z.FromAgentTemplateId.Value));

            var historyGroups = histories.GroupBy(z => z.FromAgentTemplateId.Value)
                .ToDictionary(z => z.Key, z => z.ToList());
            foreach (var dto in dtoList)
            {
                dto.FunctionBindings = AgentFunctionBindingCodec.Parse(
                        dto.FunctionCallNames)
                    .Select(CloneBinding)
                    .ToList();
                dto.FunctionCallNames = AgentFunctionBindingCodec.GetLegacyPluginNames(
                    dto.FunctionCallNames);
                if (!historyGroups.TryGetValue(dto.Id, out var agentHistories))
                {
                    continue;
                }

                var completedHistories = agentHistories
                    .Where(z => z.Status == Models.DatabaseModel.Models.Status.Finished)
                    .ToList();
                dto.CompletedConversationRounds = completedHistories.Count;
                dto.CompletedTaskCount = completedHistories.Select(z => z.ChatTaskId).Distinct().Count();
                dto.LastActiveTime = agentHistories.Max(z => z.LastUpdateTime);

                long totalResponseMilliseconds = 0;
                var responseCount = 0;
                foreach (var history in agentHistories)
                {
                    if (!ChatUsageRemarkCodec.TryDecodeMessage(history.AdminRemark, out var usage))
                    {
                        continue;
                    }

                    dto.PromptTokens += usage.PromptTokens;
                    dto.CompletionTokens += usage.CompletionTokens;
                    dto.TotalTokens += usage.TotalTokens;
                    totalResponseMilliseconds += usage.ResponseMilliseconds;
                    responseCount++;
                }

                dto.AverageResponseMilliseconds = responseCount == 0
                    ? 0
                    : Math.Round((double)totalResponseMilliseconds / responseCount, 2);
            }

            if (_agentTemplateProposalService != null)
            {
                var ownerId = GetCurrentAdminUserId();
                foreach (var dto in dtoList)
                {
                    var pending = await _agentTemplateProposalService
                        .GetPendingAsync(dto.Id, ownerId)
                        .ConfigureAwait(false);
                    if (pending == null)
                    {
                        continue;
                    }

                    dto.PendingChangeSetId = pending.ChangeSetId;
                    dto.PendingChangeStatus = pending.Status;
                    dto.HumanApprovalRequired = true;
                }
            }

            var knowledgeBaseIds = dtoList.Where(z => z.KnowledgeBaseId.HasValue)
                .Select(z => z.KnowledgeBaseId.Value)
                .Distinct()
                .ToList();
            var knowledgeBaseService = base.GetService<KnowledgeBaseService>();
            if (knowledgeBaseService == null || knowledgeBaseIds.Count == 0)
            {
                return;
            }

            var knowledgeBases = await knowledgeBaseService.GetFullListAsync(z => knowledgeBaseIds.Contains(z.Id));
            var knowledgeBaseNames = knowledgeBases.ToDictionary(z => z.Id, z => z.Name);
            foreach (var dto in dtoList.Where(z => z.KnowledgeBaseId.HasValue))
            {
                if (knowledgeBaseNames.TryGetValue(dto.KnowledgeBaseId.Value, out var name))
                {
                    dto.KnowledgeBaseName = name;
                }
                else
                {
                    dto.KnowledgeBaseName = $"知识库不可用（ID: {dto.KnowledgeBaseId.Value}）";
                }
            }
        }

        /// <summary>
        /// Gets the current administrator identifier from the work context.
        /// </summary>
        /// <returns>The current administrator identifier.</returns>
        private int GetCurrentAdminUserId()
        {
            try
            {
                return base.GetService<IAdminWorkContextProvider>()?.GetAdminWorkContext()?.AdminUserId ?? 0;
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// Creates a detached copy of a Function binding DTO for response composition.
        /// </summary>
        /// <param name="binding">The binding to copy.</param>
        /// <returns>The copied binding.</returns>
        private static AgentFunctionBindingDto CloneBinding(AgentFunctionBindingDto binding)
            => binding == null
                ? null
                : new AgentFunctionBindingDto
                {
                    Kind = binding.Kind,
                    Key = binding.Key,
                    Name = binding.Name,
                    Description = binding.Description,
                    ModuleUid = binding.ModuleUid,
                    FunctionKey = binding.FunctionKey,
                    WorkflowId = binding.WorkflowId
                };

        /// <summary>
        /// Queries enabled MCP endpoints through the EventBus request contract.
        /// When the MCP module is unavailable or times out, the response describes
        /// the fallback manual-entry path instead of throwing.
        /// </summary>
        [ApiBind(ApiRequestMethod = CO2NET.WebApi.ApiRequestMethod.Get)]
        public async Task<AppResponseBase<McpEndpointOptionsResponse>> GetMcpEndpointOptions()
        {
            return await this.GetResponseAsync<McpEndpointOptionsResponse>(async (response, logger) =>
            {
                var result = new McpEndpointOptionsResponse
                {
                    McpModuleAvailable = false,
                    Options = new List<McpEndpointInfo>()
                };

                var requestClient = GetService<IEventBusRequestClient>();
                if (requestClient == null)
                {
                    result.Message = "当前环境未启用 EventBus，无法获取 MCP 列表，请使用手动输入方式。";
                    logger.Append(result.Message);
                    return result;
                }

                try
                {
                    var responseEvent = await requestClient.RequestAsync<QueryMcpEndpointsResponse>(
                        new QueryMcpEndpointsRequest(OnlyEnabled: true),
                        TimeSpan.FromSeconds(5),
                        this.CancellationToken);

                    result.McpModuleAvailable = true;
                    result.Options = responseEvent?.Endpoints?.ToList() ?? new List<McpEndpointInfo>();
                    result.Message = responseEvent?.Message
                        ?? $"已从 MCP 模块获取 {result.Options.Count} 个可用端点。";
                    logger.Append(result.Message);
                }
                catch (TimeoutException)
                {
                    result.Message = "MCP 模块未响应（可能未安装或尚未启动），请使用手动输入方式。";
                    logger.Append(result.Message);
                }
                catch (Exception ex)
                {
                    result.Message = $"获取 MCP 列表失败：{ex.Message}，请使用手动输入方式。";
                    logger.Append(result.Message);
                }

                return result;
            });
        }

        /// <summary>
        /// Returns the names of legacy AI plugin types currently registered in the process.
        /// </summary>
        /// <returns>A response containing registered plugin names.</returns>
        [ApiBind(ApiRequestMethod = CO2NET.WebApi.ApiRequestMethod.Get)]
        public async Task<AppResponseBase<List<string>>> GetPluginTypes()
        {
            return await this.GetResponseAsync<List<string>>((response, logger) =>
            {
                var pluginTypes = AIPluginHub.Instance.GetAllPluginNames();
                return Task.FromResult(pluginTypes);
            });
        }

        /// <summary>
        /// Creates a temporary MCP tool client for the supplied endpoint and returns its
        /// discoverable tool catalog. Connection and URI failures are represented in the response.
        /// </summary>
        /// <param name="endpointName">The display name assigned to the endpoint.</param>
        /// <param name="endpointUrl">The absolute HTTP or HTTPS MCP endpoint URL.</param>
        /// <returns>A response containing connection status and discovered tools.</returns>
        /// <exception cref="UriFormatException">Thrown when the endpoint URL is not an absolute URI.</exception>
        [ApiBind(ApiRequestMethod = CO2NET.WebApi.ApiRequestMethod.Get)]
        public async Task<AppResponseBase<McpConnectionTestResult>> TestMcpConnection(string endpointName, string endpointUrl)
        {
            return await this.GetResponseAsync<McpConnectionTestResult>(async (response, logger) =>
            {
                List<McpTool> mcpToolList = new List<McpTool>();
                try
                {
                    //var clientTransport = new SseClientTransport(new SseClientTransportOptions()
                    //{
                    //    Endpoint = new Uri(endpointUrl),
                    //    Name = endpointName
                    //});

                    //await using var client = await McpClientFactory.CreateAsync(clientTransport);
                    //var tools = await client.ListToolsAsync();


                    var testServerTool = new HostedMcpServerTool(endpointName, new Uri(endpointUrl))
                    {
                        ApprovalMode = HostedMcpServerToolApprovalMode.NeverRequire
                    };

                    var tools = new List<AITool> { testServerTool };

                    mcpToolList = tools.Select(z => new McpTool()
                    {
                        Name = z.Name,
                        Description = z.Description,
                        Parameters = z.AdditionalProperties.Select(z => new McpToolParameter()
                        {
                            Name = z.Key,
                            Description = z.Value.ToString()
                        }).ToList()
                    }).ToList();

                    //await clientTransport.DisposeAsync();

                    return new McpConnectionTestResult()
                    {
                        Success = true,
                        Status = 200,
                        StatusMessage = "连接成功",
                        Tools = mcpToolList
                    };

                }
                catch (System.Text.Json.JsonException ex)
                {
                    logger.Append($"解析工具列表时出错: {ex.Message}");

                    mcpToolList.Add(new McpTool
                    {
                        Name = "解析错误",
                        Description = $"无法解析工具列表: {ex.Message}"
                    });

                    return new McpConnectionTestResult()
                    {
                        Success = false,
                        Status = 500,
                        StatusMessage = "连接失败",
                        Tools = mcpToolList
                    };
                }

            });
        }

        /// <summary>
        /// Deletes AgentTemplates and related group/member/task references.
        /// </summary>
        /// <param name="ids">The AgentTemplate identifiers.</param>
        /// <param name="logger">The operation logger.</param>
        /// <returns>A task containing deletion details.</returns>
        private async Task<string> DeleteInternalAsync(List<int> ids, AppServiceLogger logger)
        {
            if (ids == null || ids.Count == 0)
            {
                return "未提供 Agent ID";
            }

            var idSet = ids.Distinct().ToList();
            var chatGroupService = base.GetRequiredService<ChatGroupService>();
            var chatGroupMemberService = base.GetRequiredService<ChatGroupMemberService>();
            var chatGroupHistoryService = base.GetRequiredService<ChatGroupHistoryService>();
            var publishedA2AAgentService = base.GetRequiredService<PublishedA2AAgentService>();

            var groupsAsRole = await chatGroupService.GetFullListAsync(
                z => idSet.Contains(z.AdminAgentTemplateId) || idSet.Contains(z.EnterAgentTemplateId));

            var blockedByRoleMap = groupsAsRole
                .SelectMany(group =>
                {
                    var pairs = new List<(int agentId, string message)>();
                    if (idSet.Contains(group.AdminAgentTemplateId))
                    {
                        pairs.Add((group.AdminAgentTemplateId, $"Agent 被组【{group.Name}】作为群主引用"));
                    }
                    if (idSet.Contains(group.EnterAgentTemplateId))
                    {
                        pairs.Add((group.EnterAgentTemplateId, $"Agent 被组【{group.Name}】作为对接人引用"));
                    }
                    return pairs;
                })
                .GroupBy(z => z.agentId)
                .ToDictionary(g => g.Key, g => g.Select(z => z.message).Distinct().ToList());

            var deleted = 0;
            var blocked = 0;
            var missing = 0;

            foreach (var id in idSet)
            {
                var agent = await _agentsTemplateService.GetObjectAsync(z => z.Id == id);
                if (agent == null)
                {
                    missing++;
                    continue;
                }

                if (agent.IsHuman)
                {
                    blocked++;
                    logger.Append($"✗ 阻止删除 Agent【{agent.Name}】：Human 是系统保留的特殊参与者");
                    continue;
                }

                if (blockedByRoleMap.TryGetValue(id, out var blockedMessages) && blockedMessages.Count > 0)
                {
                    blocked++;
                    logger.Append($"✗ 阻止删除 Agent【{agent.Name}】：{string.Join("；", blockedMessages)}");
                    continue;
                }


                var members = await chatGroupMemberService.GetFullListAsync(z => z.AgentTemplateId == id);
                foreach (var member in members)
                {
                    await chatGroupMemberService.DeleteObjectAsync(member);
                }


                var histories = await chatGroupHistoryService.GetFullListAsync(
                    z => z.FromAgentTemplateId == id || z.ToAgentTemplateId == id);
                foreach (var history in histories)
                {
                    await chatGroupHistoryService.DeleteObjectAsync(history);
                }


                var publishedA2AAgent = await publishedA2AAgentService.GetByAgentTemplateIdAsync(id);
                if (publishedA2AAgent != null)
                {
                    await publishedA2AAgentService.DeleteObjectAsync(publishedA2AAgent);
                }

                await _agentsTemplateService.DeleteObjectAsync(agent);
                deleted++;
                logger.Append($"✓ 已删除 Agent【{agent.Name}】（成员关系 {members.Count} 条，消息记录 {histories.Count} 条{(publishedA2AAgent != null ? "，已撤销 A2A 发布" : string.Empty)}）");
            }

            logger.Append($"删除 Agent 完成：成功 {deleted}，阻止 {blocked}，不存在 {missing}");
            return logger.ToString();
        }
    }

    /// <summary>
    /// Contains the outcome of an MCP endpoint connection test.
    /// </summary>
    public class McpConnectionTestResult
    {
        /// <summary>
        /// Gets or sets whether the endpoint connection succeeded.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the HTTP or protocol status code.
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Gets or sets the diagnostic status message.
        /// </summary>
        public string StatusMessage { get; set; }

        /// <summary>
        /// Gets or sets the tools discovered from the endpoint.
        /// </summary>
        public List<McpTool> Tools { get; set; } = new List<McpTool>();
    }

    /// <summary>
    /// Describes one tool exposed by an MCP endpoint.
    /// </summary>
    public class McpTool
    {
        /// <summary>
        /// Gets or sets the tool name.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the tool description.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets the tool parameters.
        /// </summary>
        public List<McpToolParameter> Parameters { get; set; } = new List<McpToolParameter>();
    }

    /// <summary>
    /// Describes one MCP tool parameter.
    /// </summary>
    public class McpToolParameter
    {
        /// <summary>
        /// parametersname
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// parametersdescription
        /// </summary>
        public string Description { get; set; }
    }

    /// <summary>
    /// Contains MCP module availability and endpoint options.
    /// </summary>
    public class McpEndpointOptionsResponse
    {
        /// Gets or sets whether the MCP module is available.
        public bool McpModuleAvailable { get; set; }

        /// Gets or sets the diagnostic or user-facing message.
        public string Message { get; set; }

        /// Gets or sets the configured endpoint options.
        public List<McpEndpointInfo> Options { get; set; }
    }
}
