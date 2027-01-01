/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WorkBuddyChatToolAppService.cs
    File description: Senparc.Xncf.WorkBuddy.Application.ChatTools related implementation

    Created by: Senparc - 20261209

    Modified by: Senparc - 20261227
    Change description: v0.1.1-preview.11 Extend WorkBuddy integration and administration capabilities.

----------------------------------------------------------------*/

using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Ncf.XncfBase.FunctionRenders;
using Senparc.Xncf.WorkBuddy.Domain.Services;

namespace Senparc.Xncf.WorkBuddy.Application.ChatTools;

public sealed class WorkBuddyChatToolAppService(
    IServiceProvider serviceProvider,
    WorkBuddyRunService runs,
    IConfiguration configuration,
    IAdminWorkContextProvider adminWorkContextProvider) : AppServiceBase(serviceProvider)
{
    private readonly WorkBuddyRunService _runs = runs;
    private readonly IConfiguration _configuration = configuration;
    private readonly IAdminWorkContextProvider _adminWorkContextProvider = adminWorkContextProvider;

    [FunctionRender(
        typeof(WorkBuddyResource),
        "AdminChat.Function.StartWorkBuddy",
        "Start a CodeBuddy Code task.",
        typeof(Register))]
    public Task<StringAppResponse> StartWorkBuddy(WorkBuddyChatRunRequest request)
    {
        return this.GetStringResponseAsync(async (_, logger) =>
        {
            if (string.IsNullOrWhiteSpace(request?.Prompt))
            {
                return "prompt is required.";
            }

            var ownerId = _adminWorkContextProvider.GetAdminWorkContext().AdminUserId;
            var options = GetOptions();
            var run = await _runs.StartAsync(
                options,
                new Senparc.AI.WorkBuddy.WorkBuddyRunRequest
                {
                    Prompt = request.Prompt,
                    SessionId = request.SessionId,
                    WorkingDirectory = request.WorkingDirectory
                },
                ownerId).ConfigureAwait(false);
            logger.Append(JsonSerializer.Serialize(new
            {
                kind = "admin-chat-action",
                actions = new[]
                {
                    new
                    {
                        type = "codebuddy-run",
                        task = new
                        {
                            RunId = run.Id,
                            Prompt = run.Prompt,
                            Status = run.Status.ToString(),
                            OwnerId = ownerId
                        }
                    }
                }
            }));
            return logger.GetLogs();
        });
    }

    [FunctionRender(
        typeof(WorkBuddyResource),
        "AdminChat.Function.GetWorkBuddyStatus",
        "Read a CodeBuddy Code run status.",
        typeof(Register))]
    public Task<StringAppResponse> GetWorkBuddyStatus(WorkBuddyChatStatusRequest request)
    {
        return this.GetStringResponseAsync(async (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(request?.RunId))
            {
                return "runId is required.";
            }

            var ownerId = _adminWorkContextProvider.GetAdminWorkContext().AdminUserId;
            var result = await _runs.GetAsync(request.RunId, ownerId).ConfigureAwait(false);
            return result == null ? "CodeBuddy Code run was not found." : JsonSerializer.Serialize(result);
        });
    }

    [FunctionRender(
        typeof(WorkBuddyResource),
        "AdminChat.Function.CancelWorkBuddy",
        "Cancel a CodeBuddy Code run.",
        typeof(Register))]
    public Task<StringAppResponse> CancelWorkBuddy(WorkBuddyChatStatusRequest request)
    {
        return this.GetStringResponseAsync(async (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(request?.RunId))
            {
                return "runId is required.";
            }

            var ownerId = _adminWorkContextProvider.GetAdminWorkContext().AdminUserId;
            var cancelled = await _runs.CancelAsync(request.RunId, ownerId).ConfigureAwait(false);
            return JsonSerializer.Serialize(new { request.RunId, cancelled });
        });
    }

    [FunctionRender(
        typeof(WorkBuddyResource),
        "AdminChat.Function.ListWorkBuddySessions",
        "List CodeBuddy Code sessions.",
        typeof(Register))]
    public Task<StringAppResponse> ListWorkBuddySessions()
    {
        return this.GetStringResponseAsync(async (_, _) =>
        {
            return JsonSerializer.Serialize(await _runs.ListSessionsAsync(GetOptions()).ConfigureAwait(false));
        });
    }

    private WorkBuddyConnectionOptions GetOptions() => WorkBuddyConnectionOptions.From(new Dictionary<string, string>
    {
        ["baseAddress"] = GetConfiguration("BaseAddress", "http://127.0.0.1:8080"),
        ["apiPrefix"] = GetConfiguration("ApiPrefix", "/api/v1"),
        ["bearerToken"] = GetConfiguration("BearerToken", string.Empty),
        ["timeoutSeconds"] = GetConfiguration("TimeoutSeconds", "60")
    });

    private string GetConfiguration(string key, string fallback) =>
        _configuration[$"CodeBuddy:{key}"]
        ?? _configuration[$"WorkBuddy:{key}"]
        ?? fallback;
}

public sealed class WorkBuddyChatRunRequest
{
    public string Prompt { get; set; } = string.Empty;
    public string? SessionId { get; set; }
    public string? WorkingDirectory { get; set; }
}

public sealed class WorkBuddyChatStatusRequest
{
    public string? RunId { get; set; }
}
