/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Index.cshtml.cs
    File description: Visual official-account MessageHandler flows

    Created by: Senparc - 20261225

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Ncf.Service;
using Senparc.Ncf.Shared.Abstractions.Admin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.MessageHandler;

public sealed class IndexModel : Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager.BaseAdminWeixinManagerModel
{
    private readonly MpAccountService _accounts;
    private readonly ServiceBase<WeixinAutoReplyRule> _rules;
    private readonly IReadOnlyList<IAdminAssigneeDirectory> _assigneeDirectories;

    public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
    public IReadOnlyList<AdminAssigneeInfo> Assignees { get; private set; } = Array.Empty<AdminAssigneeInfo>();
    public int AccountId { get; private set; }

    public IndexModel(
        Lazy<XncfModuleService> xncfModuleService,
        MpAccountService accounts,
        ServiceBase<WeixinAutoReplyRule> rules,
        IEnumerable<IAdminAssigneeDirectory> assigneeDirectories)
        : base(xncfModuleService)
    {
        _accounts = accounts;
        _rules = rules;
        _assigneeDirectories = assigneeDirectories?.ToArray()
            ?? Array.Empty<IAdminAssigneeDirectory>();
    }

    public async Task OnGetAsync(int accountId = 0)
    {
        Accounts = await _accounts.GetObjectListAsync(
                0,
                0,
                account => account.Enabled,
                account => account.Id,
                OrderingType.Descending)
            .ConfigureAwait(false);
        AccountId = accountId > 0
            ? accountId
            : Accounts.FirstOrDefault()?.Id ?? 0;
        Assignees = await GetAssigneesAsync(HttpContext.RequestAborted)
            .ConfigureAwait(false);
    }

    public async Task<IActionResult> OnGetDataAjaxAsync(int accountId)
    {
        await EnsureAccountAsync(accountId).ConfigureAwait(false);
        var rules = await _rules.GetFullListAsync(
                item => item.MpAccountId == accountId &&
                        item.ReplyType == "flow",
                item => item.Priority,
                OrderingType.Ascending)
            .ConfigureAwait(false);
        return Ok(new
        {
            flows = rules.Select(ToFlowDto).ToArray(),
            assignees = await GetAssigneesAsync(HttpContext.RequestAborted)
        });
    }

    public async Task<IActionResult> OnPostSaveAjaxAsync([FromBody] FlowRequest request)
    {
        if (request == null || request.AccountId <= 0 ||
            string.IsNullOrWhiteSpace(request.Name))
        {
            return Ok(new { }, false, "消息处理流程参数不完整。");
        }
        await EnsureAccountAsync(request.AccountId).ConfigureAwait(false);
        var definition = ValidateDefinition(request.DefinitionJson);
        var rule = request.Id > 0
            ? await _rules.GetObjectAsync(item =>
                    item.Id == request.Id &&
                    item.MpAccountId == request.AccountId &&
                    item.ReplyType == "flow")
                .ConfigureAwait(false)
            : new WeixinAutoReplyRule(
                request.AccountId,
                request.Name,
                request.TriggerType,
                request.Keywords,
                "flow",
                definition,
                request.Priority,
                request.Enabled);
        if (rule == null)
        {
            return Ok(new { }, false, "消息处理流程不存在。");
        }
        if (request.Id > 0)
        {
            rule.Update(
                request.Name,
                request.TriggerType,
                request.Keywords,
                "flow",
                definition,
                request.Priority,
                request.Enabled);
        }
        await _rules.SaveObjectAsync(rule).ConfigureAwait(false);
        return Ok(new { id = rule.Id });
    }

    public async Task<IActionResult> OnPostDeleteAjaxAsync([FromBody] IdRequest request)
    {
        var rule = request == null
            ? null
            : await _rules.GetObjectAsync(item =>
                    item.Id == request.Id &&
                    item.MpAccountId == request.AccountId &&
                    item.ReplyType == "flow")
                .ConfigureAwait(false);
        if (rule == null)
        {
            return Ok(new { }, false, "消息处理流程不存在。");
        }
        await _rules.DeleteObjectAsync(rule).ConfigureAwait(false);
        return Ok(new { id = request.Id });
    }

    private async Task EnsureAccountAsync(int accountId)
    {
        var account = await _accounts.GetObjectAsync(item => item.Id == accountId)
            .ConfigureAwait(false);
        if (account == null || !account.Enabled)
        {
            throw new InvalidOperationException("公众号配置不存在或已停用。");
        }
    }

    private static object ToFlowDto(WeixinAutoReplyRule rule)
    {
        try
        {
            using var document = JsonDocument.Parse(rule.ReplyContent ?? "{}");
            return new
            {
                rule.Id,
                rule.Name,
                rule.TriggerType,
                rule.Keywords,
                rule.Priority,
                rule.Enabled,
                definitionJson = document.RootElement.GetRawText()
            };
        }
        catch (JsonException)
        {
            return new
            {
                rule.Id,
                rule.Name,
                rule.TriggerType,
                rule.Keywords,
                rule.Priority,
                rule.Enabled,
                definitionJson = "{\"version\":1,\"actions\":[]}"
            };
        }
    }

    private static string ValidateDefinition(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > 100_000)
        {
            throw new InvalidOperationException("消息处理流程 JSON 不能为空且不能超过 100000 个字符。");
        }
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("actions", out var actions) ||
            actions.ValueKind != JsonValueKind.Array ||
            actions.GetArrayLength() > 20)
        {
            throw new InvalidOperationException("消息处理流程必须包含不超过 20 个 actions。");
        }
        foreach (var action in actions.EnumerateArray())
        {
            if (!action.TryGetProperty("type", out var typeElement) ||
                typeElement.ValueKind != JsonValueKind.String)
            {
                throw new InvalidOperationException("消息处理动作缺少 type。");
            }
            var type = typeElement.GetString();
            if (type is not ("sendText" or "handoff" or "close" or "markProcessed"))
            {
                throw new InvalidOperationException($"不支持的消息处理动作：{type}");
            }
            if (type == "sendText" &&
                (!action.TryGetProperty("content", out var content) ||
                 content.ValueKind != JsonValueKind.String ||
                 string.IsNullOrWhiteSpace(content.GetString()) ||
                 content.GetString()!.Length > 1000))
            {
                throw new InvalidOperationException("发送文本动作必须包含不超过 1000 个字符的 content。");
            }
            if (type == "handoff" &&
                action.TryGetProperty("adminUserId", out var admin) &&
                (admin.ValueKind != JsonValueKind.Number ||
                 !admin.TryGetInt32(out var adminId) ||
                 adminId < 0))
            {
                throw new InvalidOperationException("handoff 的 adminUserId 无效。");
            }
        }
        return document.RootElement.GetRawText();
    }

    private async Task<IReadOnlyList<AdminAssigneeInfo>> GetAssigneesAsync(
        CancellationToken cancellationToken)
    {
        foreach (var directory in _assigneeDirectories)
        {
            var users = await directory.GetAssignableAsync(cancellationToken)
                .ConfigureAwait(false);
            if (users.Count > 0)
            {
                return users;
            }
        }
        return Array.Empty<AdminAssigneeInfo>();
    }

    public class IdRequest
    {
        public int AccountId { get; set; }
        public int Id { get; set; }
    }

    public sealed class FlowRequest : IdRequest
    {
        public string Name { get; set; }
        public string TriggerType { get; set; } = "keyword";
        public string Keywords { get; set; }
        public int Priority { get; set; } = 100;
        public bool Enabled { get; set; } = true;
        public string DefinitionJson { get; set; } = "{\"version\":1,\"actions\":[]}";
    }
}
