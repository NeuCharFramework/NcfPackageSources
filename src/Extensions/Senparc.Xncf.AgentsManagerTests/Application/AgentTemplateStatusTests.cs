/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AgentTemplateStatusTests.cs
    File description: Related implementation.

    Created by: Senparc - 20260813

----------------------------------------------------------------*/

using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Senparc.Xncf.AgentsManager.Domain.Services;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models.Dto;
using Senparc.Xncf.AgentsManager.OHS.Local.AppService;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.AgentsManager.Application.Dtos;
using Senparc.Xncf.PromptRange.Domain.Services;
using Senparc.Ncf.Shared.Abstractions.Looping;

namespace Senparc.Xncf.AgentsManagerTests.Application;

[TestClass]
public class AgentTemplateStatusTests : AgentsManagerTestBase
{
    private const string ManualPrompt = "你是一位知识库专家，负责从知识库中查找内容，回复问题";

    [TestMethod]
    public async Task GetItemStatus_ShouldReturnAgentOnlyForManualPrompt()
    {
        var agentTemplateService = _serviceProvider.GetRequiredService<AgentsTemplateService>();
        var agentTemplate = new AgentTemplate(
            "知识库专家-手动 Prompt 回归测试",
            ManualPrompt,
            true,
            "",
            ManualPrompt,
            HookRobotType.None,
            "");

        await agentTemplateService.SaveObjectAsync(agentTemplate);

        try
        {
            var appService = new AgentTemplateAppService(
                _serviceProvider,
                agentTemplateService,
                _serviceProvider.GetRequiredService<PromptItemService>(),
                _serviceProvider.GetRequiredService<PromptRangeService>());

            var response = await appService.GetItemStatus(agentTemplate.Id);

            Assert.IsTrue(response.Success == true, response.ErrorMessage);
            Assert.IsNotNull(response.Data?.AgentTemplateStatus);
            Assert.AreEqual(agentTemplate.Id, response.Data.AgentTemplateStatus.AgentTemplateDto.Id);
            Assert.IsNull(response.Data.AgentTemplateStatus.PromptItemDto);
            Assert.IsNull(response.Data.AgentTemplateStatus.PromptRangeDto);
            Assert.IsNull(response.Data.AgentTemplateStatus.AIModelDto);
        }
        finally
        {
            await agentTemplateService.DeleteObjectAsync(agentTemplate);
        }
    }

    [TestMethod]
    public async Task AgentTemplateManage_ShouldStoreManualPromptAsSystemMessage()
    {
        var agentTemplateService = _serviceProvider.GetRequiredService<AgentsTemplateService>();
        var agentTemplate = new AgentTemplate(
            "知识库专家-编辑前",
            "编辑前的系统消息",
            true,
            "",
            "编辑前的系统消息",
            HookRobotType.None,
            "");

        await agentTemplateService.SaveObjectAsync(agentTemplate);

        try
        {
            var appService = new AgentTemplateAppService(
                _serviceProvider,
                agentTemplateService,
                _serviceProvider.GetRequiredService<PromptItemService>(),
                _serviceProvider.GetRequiredService<PromptRangeService>());

            var response = await appService.AgentTemplateManage(new AgentTemplate_ManageRequest
            {
                Id = agentTemplate.Id,
                Name = "知识库专家-编辑后",
                SystemMessagePromptCode = ManualPrompt,
                Description = "手动 Prompt 回归测试",
                HookRobotType = HookRobotType.None.ToString(),
                HookRobotParameter = ""
            });

            Assert.IsTrue(response.Success == true, response.ErrorMessage ?? response.Data);
            var updated = await agentTemplateService.GetObjectAsync(z => z.Id == agentTemplate.Id);
            Assert.IsNotNull(updated);
            Assert.AreEqual(ManualPrompt, updated.SystemMessage);
            Assert.AreEqual(ManualPrompt, updated.PromptCode);
        }
        finally
        {
            var saved = await agentTemplateService.GetObjectAsync(z => z.Id == agentTemplate.Id);
            if (saved != null)
            {
                await agentTemplateService.DeleteObjectAsync(saved);
            }
        }
    }

    [TestMethod]
    public async Task SetItem_NewAgentUsesDisabledPlaceholderAndProposal()
    {
        var agentTemplateService = _serviceProvider.GetRequiredService<AgentsTemplateService>();
        var aiModel = await _serviceProvider.GetRequiredService<AIModelService>()
            .GetObjectAsync(item => true);
        Assert.IsNotNull(aiModel);
        var httpContextAccessor = _serviceProvider.GetRequiredService<IHttpContextAccessor>();
        var originalHttpContext = httpContextAccessor.HttpContext;
        httpContextAccessor.HttpContext = new DefaultHttpContext
        {
            RequestServices = _serviceProvider,
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "42")],
                "AdminCookie"))
        };
        var appService = new AgentTemplateAppService(
            _serviceProvider,
            agentTemplateService,
            _serviceProvider.GetRequiredService<PromptItemService>(),
            _serviceProvider.GetRequiredService<PromptRangeService>(),
            agentTemplateProposalService: _serviceProvider.GetRequiredService<AgentTemplateProposalService>());

        try
        {
            var response = await appService.SetItem(new AgentTemplateDto_UpdateOrCreate
            {
                Name = "Proposal-first new Agent regression",
                SystemMessage = "A safe proposal-first Agent.",
                PromptCode = "A safe proposal-first Agent.",
                Description = "Proposal-first regression",
                Enable = true,
                HookRobotType = HookRobotType.None,
                ModelBinding = AgentModelBindingMode.ManualAiModel,
                AiModelId = aiModel.Id
            });

            Assert.IsTrue(response.Success == true, response.ErrorMessage);
            Assert.IsNotNull(response.Data);
            Assert.IsTrue(response.Data.Id > 0);
            Assert.IsFalse(string.IsNullOrWhiteSpace(response.Data.PendingChangeSetId));
            Assert.AreEqual("AwaitingApproval", response.Data.PendingChangeStatus);

            var placeholder = await agentTemplateService.GetObjectAsync(
                item => item.Id == response.Data.Id);
            Assert.IsNotNull(placeholder);
            Assert.IsFalse(placeholder.Enable);
            StringAssert.Contains(
                placeholder.SystemMessage,
                "Pending AgentTemplate proposal");
        }
        finally
        {
            httpContextAccessor.HttpContext = originalHttpContext;
        }
    }

    [TestMethod]
    public async Task SetItem_ExistingAgentProposal_PromotesEditedFields()
    {
        var agentTemplateService = _serviceProvider.GetRequiredService<AgentsTemplateService>();
        var proposalService = _serviceProvider.GetRequiredService<AgentTemplateProposalService>();
        var changeSetService = _serviceProvider.GetRequiredService<Senparc.Xncf.SystemManager.Domain.Services.LoopingChangeSetService>();
        var aiModel = await _serviceProvider.GetRequiredService<AIModelService>()
            .GetObjectAsync(item => true);
        Assert.IsNotNull(aiModel);

        var agentTemplate = new AgentTemplate(
            "编辑前 Agent",
            ManualPrompt,
            true,
            "编辑前",
            ManualPrompt,
            HookRobotType.None,
            "");
        await agentTemplateService.SaveObjectAsync(agentTemplate);

        var httpContextAccessor = _serviceProvider.GetRequiredService<IHttpContextAccessor>();
        var originalHttpContext = httpContextAccessor.HttpContext;
        httpContextAccessor.HttpContext = new DefaultHttpContext
        {
            RequestServices = _serviceProvider,
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "42")],
                "AdminCookie"))
        };

        try
        {
            var appService = new AgentTemplateAppService(
                _serviceProvider,
                agentTemplateService,
                _serviceProvider.GetRequiredService<PromptItemService>(),
                _serviceProvider.GetRequiredService<PromptRangeService>(),
                agentTemplateProposalService: proposalService);

            var response = await appService.SetItem(new AgentTemplateDto_UpdateOrCreate
            {
                Id = agentTemplate.Id,
                Name = "编辑后 Agent",
                SystemMessage = ManualPrompt + "（已更新）",
                PromptCode = ManualPrompt + "（已更新）",
                Description = "编辑后",
                Enable = false,
                HookRobotType = HookRobotType.None,
                HookRobotParameter = "编辑后的 Hook 参数",
                McpEndpoints = "{\"endpoint\":{\"url\":\"https://example.test/mcp\"}}",
                ModelBinding = AgentModelBindingMode.ManualAiModel,
                AiModelId = aiModel.Id
            });

            Assert.IsTrue(response.Success == true, response.ErrorMessage);
            Assert.AreEqual("AwaitingApproval", response.Data?.PendingChangeStatus);

            var changeSet = (await changeSetService.GetPendingApprovalListAsync())
                .Single(item => item.TargetType == ChangeSetTargetType.Agent
                    && item.TargetId == agentTemplate.Id.ToString());
            await changeSetService.ApproveAsync(changeSet, 42);
            await changeSetService.TransitionAsync(changeSet, ChangeSetStatus.Applying);
            await changeSetService.TransitionAsync(changeSet, ChangeSetStatus.Validating);
            await changeSetService.TransitionAsync(changeSet, ChangeSetStatus.ReadyToPromote);
            await changeSetService.PromoteAsync(changeSet);

            var promoted = await agentTemplateService.GetObjectAsync(item => item.Id == agentTemplate.Id);
            Assert.IsNotNull(promoted);
            Assert.AreEqual("编辑后 Agent", promoted.Name);
            Assert.AreEqual("编辑后", promoted.Description);
            Assert.IsFalse(promoted.Enable);
            Assert.AreEqual(ManualPrompt + "（已更新）", promoted.SystemMessage);
            Assert.AreEqual("编辑后的 Hook 参数", promoted.HookRobotParameter);
            Assert.AreEqual(
                "{\"endpoint\":{\"url\":\"https://example.test/mcp\"}}",
                promoted.McpEndpoints);
        }
        finally
        {
            httpContextAccessor.HttpContext = originalHttpContext;
            var saved = await agentTemplateService.GetObjectAsync(item => item.Id == agentTemplate.Id);
            if (saved != null)
            {
                await agentTemplateService.DeleteObjectAsync(saved);
            }
        }
    }

    [TestMethod]
    public async Task AgentTemplateRunner_ShouldUseManualPromptAsInstructions()
    {
        RequireRealAiBackend(nameof(AgentTemplateRunner_ShouldUseManualPromptAsInstructions));
        Assert.IsFalse(AgentTemplateRunner.IsPromptRangeReference(ManualPrompt));

        var template = new AgentTemplate(
            "知识库专家-运行回归测试",
            ManualPrompt,
            true,
            "",
            ManualPrompt,
            HookRobotType.None,
            "");
        var runner = _serviceProvider.GetRequiredService<AgentTemplateRunner>();

        var build = await runner.BuildAsync(
            template,
            "测试问题",
            AgentTemplateRunRequest.ForPublishedA2A(template.Id, "manual-prompt-regression", false));

        Assert.IsTrue(build.Success, build.ErrorMessage);
        Assert.AreEqual(ManualPrompt, build.AgentOptions.ChatOptions.Instructions);
    }
}
