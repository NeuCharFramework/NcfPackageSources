using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Senparc.AI;
using Senparc.Xncf.AgentsManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Domain.Services;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models;
using Senparc.Xncf.AgentsManagerTests;
using Senparc.Xncf.AIKernel.Domain.Models;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.AIKernel.Models;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;

namespace Senparc.Xncf.AgentsManager.Domain.Services.Tests;

[TestClass]
public sealed class ChatGroupHumanApprovalIntegrationTests : AgentsManagerTestBase
{
    [TestMethod]
    [DoNotParallelize]
    public async Task ChatGroupService_ResumesApprovedToolThroughFastApiTransport()
    {
        await using var modelServer = await LocalOpenAiServer.StartAsync();

        var aiModelService = _serviceProvider.GetRequiredService<AIModelService>();
        var aiModel = new AIModel(
            "looping-fastapi",
            modelServer.Endpoint,
            AiPlatform.FastAPI,
            string.Empty,
            "looping-test-key",
            string.Empty,
            "Looping test transport",
            2000,
            "Looping FastAPI",
            "looping-chat",
            ConfigModelType.Chat);
        await aiModelService.SaveObjectAsync(aiModel);

        var templateService = _serviceProvider.GetRequiredService<AgentsTemplateService>();
        var crawler = await templateService.GetObjectAsync(item => item.Name == "爬虫机器人");
        Assert.IsNotNull(crawler);

        var groupService = _serviceProvider.GetRequiredService<ChatGroupService>();
        var group = new ChatGroup(
            $"looping-hil-{Guid.NewGuid():N}",
            true,
            ChatGroupState.Unstart,
            "Local HIL integration test",
            crawler.Id,
            crawler.Id);
        await groupService.SaveObjectAsync(group);

        var memberService = _serviceProvider.GetRequiredService<ChatGroupMemberService>();
        await memberService.SaveObjectAsync(new ChatGroupMember(crawler.Id, crawler, group.Id));

        var correlationId = $"looping-hil-{Guid.NewGuid():N}";
        var runTask = groupService.RunChatGroupAwaitWithResultAsync(new ChatGroupRunCommand
        {
            ChatGroupId = group.Id,
            AiModelId = aiModel.Id,
            Name = "Looping HIL integration",
            PromptCommand = "Use the crawler tool to inspect the configured test page.",
            Description = "Local transport integration test",
            AdminUserId = 1,
            CorrelationId = correlationId,
            HumanRecipientUserId = "1",
            RequireHumanApproval = true,
            HumanInTheLoopLevel = HumanInTheLoopLevel.ToolApproval,
            PluginToolPermission = ToolPermissionMode.RequireApproval,
            ChatMaxRound = 2
        });

        var interactionService = _serviceProvider.GetRequiredService<AgentsManagerHumanInteractionService>();
        PendingHumanRequest? pending = null;
        for (var attempt = 0; attempt < 100 && pending == null; attempt++)
        {
            pending = interactionService
                .GetPending(correlationId, "1")
                .SingleOrDefault(item => item.RequestType == "toolApproval");
            if (pending == null)
            {
                await Task.Delay(50);
            }
        }

        Assert.IsNotNull(pending, "The production ChatGroupService did not publish a tool approval request.");
        var pendingRequest = pending!;
        var resolution = await interactionService.ResolveAsync(
            pendingRequest.RequestId,
            "1",
            new HumanInTheLoopDecision(true, "Approved by integration test"),
            correlationId);
        Assert.IsTrue(resolution.Success, resolution.Message);

        var result = await runTask.WaitAsync(TimeSpan.FromSeconds(20));
        Assert.AreEqual(ChatTask_Status.Finished, result.Status);
        Assert.IsTrue(modelServer.RequestBodies.Count >= 2);
        Assert.IsTrue(
            modelServer.RequestBodies.Skip(1).Any(ContainsToolResultMessage),
            "The resumed model request did not contain the approved tool result.");
    }

    private static bool ContainsToolResultMessage(string body)
    {
        using var document = JsonDocument.Parse(body);
        return document.RootElement
            .GetProperty("messages")
            .EnumerateArray()
            .Any(message =>
                message.TryGetProperty("role", out var role)
                && string.Equals(role.GetString(), "tool", StringComparison.Ordinal));
    }

    private sealed class LocalOpenAiServer : IAsyncDisposable
    {
        private readonly WebApplication _application;
        private int _requestNumber;

        private LocalOpenAiServer(WebApplication application, string endpoint)
        {
            _application = application;
            Endpoint = endpoint;
        }

        public string Endpoint { get; }
        public ConcurrentQueue<string> RequestBodies { get; } = new();

        public static async Task<LocalOpenAiServer> StartAsync()
        {
            var builder = WebApplication.CreateSlimBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            var application = builder.Build();
            LocalOpenAiServer server = null!;

            application.MapPost("/v1/chat/completions", async context =>
            {
                using var reader = new StreamReader(context.Request.Body, Encoding.UTF8);
                var body = await reader.ReadToEndAsync(context.RequestAborted);
                server.RequestBodies.Enqueue(body);

                context.Response.StatusCode = StatusCodes.Status200OK;
                context.Response.ContentType = "text/event-stream";
                context.Response.Headers.CacheControl = "no-cache";

                var requestNumber = Interlocked.Increment(ref server._requestNumber);
                if (requestNumber == 1)
                {
                    await server.WriteChunkAsync(
                        context,
                        new
                        {
                            id = "chatcmpl-looping-tool",
                            @object = "chat.completion.chunk",
                            created = 1700000000,
                            model = "looping-chat",
                            choices = new[]
                            {
                                new
                                {
                                    index = 0,
                                    delta = new
                                    {
                                        role = "assistant",
                                        tool_calls = new[]
                                        {
                                            new
                                            {
                                                index = 0,
                                                id = "call-looping-crawl",
                                                type = "function",
                                                function = new
                                                {
                                                    name = "Crawl",
                                                    arguments = "{\"url\":\"https://example.test/\"}"
                                                }
                                            }
                                        }
                                    },
                                    finish_reason = "tool_calls"
                                }
                            }
                        });
                }
                else
                {
                    await server.WriteChunkAsync(
                        context,
                        new
                        {
                            id = "chatcmpl-looping-final",
                            @object = "chat.completion.chunk",
                            created = 1700000001,
                            model = "looping-chat",
                            choices = new[]
                            {
                                new
                                {
                                    index = 0,
                                    delta = new { role = "assistant", content = "Approved tool execution completed." },
                                    finish_reason = "stop"
                                }
                            }
                        });
                }

                await context.Response.WriteAsync("data: [DONE]\n\n", context.RequestAborted);
                await context.Response.Body.FlushAsync(context.RequestAborted);
            });

            await application.StartAsync();
            var address = application.Urls.Single(url => url.StartsWith("http://127.0.0.1:", StringComparison.Ordinal));
            server = new LocalOpenAiServer(application, address + "/v1");
            return server;
        }

        private async Task WriteChunkAsync(HttpContext context, object payload)
        {
            await context.Response.WriteAsync(
                $"data: {JsonSerializer.Serialize(payload)}\n\n",
                context.RequestAborted);
            await context.Response.Body.FlushAsync(context.RequestAborted);
        }

        public async ValueTask DisposeAsync()
        {
            await _application.StopAsync();
            await _application.DisposeAsync();
        }
    }
}
