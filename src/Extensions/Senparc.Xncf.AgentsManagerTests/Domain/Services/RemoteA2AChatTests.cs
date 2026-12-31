/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc
    File name: RemoteA2AChatTests.cs
    Created by: Senparc - 20261231
    Creation description: Offline MAF and A2A JSON-RPC integration checks.

----------------------------------------------------------------*/

using A2A;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models.Dto;
using System.Text;
using System.Text.Json;

namespace Senparc.Xncf.AgentsManager.Domain.Services.Tests;

[TestClass]
public class RemoteA2AChatTests
{
    [TestMethod]
    [DataRow(TaskState.Completed)]
    [DataRow(TaskState.Failed)]
    public async Task MafWorkflow_ReportsOnlySuccessfulTurnAsAnswer(TaskState state)
    {
        using var peer = new Peer(false, _ => new SendMessageResponse { Task = Snapshot(state, "answer") });
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var agent = await CreateAgentAsync(peer, deadline.Token);
        var workflow = AgentWorkflowBuilder.BuildSequential([agent]);
        await using var run = await InProcessExecution.OffThread.RunStreamingAsync(
            workflow, new List<ChatMessage> { new(ChatRole.User, "question") }, cancellationToken: deadline.Token);
        Assert.IsTrue(await run.TrySendMessageAsync(new TurnToken(emitEvents: true)));
        var failed = false;
        var output = new StringBuilder();
        await foreach (var evt in run.WatchStreamAsync(blockOnPendingRequest: false, deadline.Token))
        {
            if (evt is WorkflowErrorEvent or ExecutorFailedEvent)
            {
                failed = true;
                break;
            }
            if (evt is AgentResponseUpdateEvent chunk) output.Append(chunk.Update.Text);
        }
        Assert.AreEqual(state == TaskState.Failed, failed);
        Assert.AreEqual(failed ? "" : "answer", output.ToString());
        CollectionAssert.AreEqual(new[] { "SendMessage" }, peer.Methods);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task CompletedTask_PrefersArtifactToStatus(bool streaming)
    {
        var task = Snapshot(TaskState.Completed, "done");
        task.Artifacts = [new Artifact { ArtifactId = "result", Parts = [Part.FromText("answer")] }];
        using var peer = new Peer(streaming, _ => new SendMessageResponse { Task = task });
        Assert.AreEqual("answer", await ReadTurnAsync(peer));
    }

    [TestMethod]
    public async Task CompletedStream_UsesFinalAgentTextWhenNoArtifactExists()
    {
        using var peer = new Peer(true, _ => new SendMessageResponse { Task = Snapshot(TaskState.Completed, "answer") });
        Assert.AreEqual("answer", await ReadTurnAsync(peer));
    }

    [TestMethod]
    [DataRow(false, "SendMessage")]
    [DataRow(true, "SendStreamingMessage")]
    public async Task WorkflowUpdates_RespectCardAndAcceptDirectReply(bool streaming, string method)
    {
        using var peer = new Peer(streaming, _ => new SendMessageResponse { Message = Reply("answer") });
        Assert.AreEqual("answer", await ReadTurnAsync(peer));
        CollectionAssert.AreEqual(new[] { method }, peer.Methods);
    }

    [TestMethod]
    public async Task PendingTask_QueriesSameTaskWithoutReplayingPromptOrDisplayingProgress()
    {
        using var peer = new Peer(false, index => index switch
        {
            1 => new SendMessageResponse { Task = Snapshot(TaskState.Submitted, "queued") },
            2 => Snapshot(TaskState.Working, "thinking"),
            _ => Snapshot(TaskState.Completed, "answer")
        });
        Assert.AreEqual("answer", await ReadTurnAsync(peer));
        CollectionAssert.AreEqual(new[] { "SendMessage", "GetTask", "GetTask" }, peer.Methods);
    }

    [TestMethod]
    [DataRow(TaskState.Failed, false)]
    [DataRow(TaskState.Canceled, false)]
    [DataRow(TaskState.Rejected, false)]
    [DataRow(TaskState.InputRequired, false)]
    [DataRow(TaskState.AuthRequired, false)]
    [DataRow(TaskState.Completed, false)]
    [DataRow(TaskState.Failed, true)]
    [DataRow(TaskState.Working, true)]
    public async Task UnsuccessfulOrEmptyTask_IsNotAnAnswer(TaskState state, bool streaming)
    {
        using var peer = new Peer(streaming, _ => new SendMessageResponse
        {
            Task = Snapshot(state, state == TaskState.Completed ? " " : "not an answer")
        });
        await Assert.ThrowsExceptionAsync<NcfExceptionBase>(() => ReadTurnAsync(peer));
        Assert.AreEqual(1, peer.Methods.Count);
    }

    [TestMethod]
    public async Task TransportFailure_DoesNotReplaySend()
    {
        using var peer = new Peer(false, _ => throw new HttpRequestException("offline"));
        await Assert.ThrowsExceptionAsync<HttpRequestException>(() => ReadTurnAsync(peer));
        Assert.AreEqual(1, peer.Methods.Count);
    }

    [TestMethod]
    public async Task PendingTask_HasOneDeadlineAcrossPolls()
    {
        using var peer = new Peer(false, index => index == 1
            ? new SendMessageResponse { Task = Snapshot(TaskState.Submitted, "queued") }
            : Snapshot(TaskState.Working, "thinking"));
        using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var agent = await CreateAgentAsync(peer, guard.Token, 1);
        await Assert.ThrowsExceptionAsync<TimeoutException>(() => agent.RunAsync("question", cancellationToken: guard.Token));
        Assert.AreEqual(1, peer.Methods.Count(method => method == "SendMessage"));
        Assert.IsTrue(peer.Methods.Contains("GetTask"));
    }

    [TestMethod]
    public async Task CallerCancellation_StopsPendingTask()
    {
        using var cancellation = new CancellationTokenSource();
        using var peer = new Peer(false, _ =>
        {
            cancellation.CancelAfter(50);
            return new SendMessageResponse { Task = Snapshot(TaskState.Working, "progress") };
        });
        try
        {
            await ReadTurnAsync(peer, cancellation.Token);
            Assert.Fail("Caller cancellation should interrupt the turn.");
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            Assert.AreEqual(1, peer.Methods.Count);
        }
    }

    private static Task<Microsoft.Agents.AI.AIAgent> CreateAgentAsync(Peer peer, CancellationToken token, int timeoutSeconds = 5)
    {
        var factory = new RemoteA2AAgentFactory(peer, new ConfigurationBuilder().Build(), NullLoggerFactory.Instance);
        return factory.CreateAsync(new RemoteAgent(new RemoteAgentDto
        {
            Name = "remote", AgentCardUrl = Peer.Url, TimeoutSeconds = timeoutSeconds
        }), token);
    }

    private static async Task<string> ReadTurnAsync(Peer peer, CancellationToken token = default)
    {
        var agent = await CreateAgentAsync(peer, token);
        var output = new StringBuilder();
        await foreach (var update in agent.RunStreamingAsync("question", cancellationToken: token))
        {
            output.Append(update.Text);
        }
        return output.ToString();
    }

    private static Message Reply(string text) => new()
    {
        MessageId = "reply", ContextId = "context", Role = Role.Agent, Parts = [Part.FromText(text)]
    };

    private static AgentTask Snapshot(TaskState state, string text) => new()
    {
        Id = "job", ContextId = "context", Status = new() { State = state, Message = Reply(text) }
    };

    private sealed class Peer(bool streaming, Func<int, object> respond) : HttpMessageHandler, IHttpClientFactory
    {
        public const string Url = "https://192.0.2.1/a2a/test";
        public List<string> Methods { get; } = [];
        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (request.Method == HttpMethod.Get)
            {
                return Json(new AgentCard
                {
                    Name = "peer", Version = "1", Description = "test",
                    SupportedInterfaces = [new() { Url = Url, ProtocolBinding = "JSONRPC", ProtocolVersion = "1.0" }],
                    Capabilities = new() { Streaming = streaming }, Skills = [],
                    DefaultInputModes = ["text/plain"], DefaultOutputModes = ["text/plain"]
                });
            }

            using var payload = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
            var rpc = payload.RootElement;
            var method = rpc.GetProperty("method").GetString()!;
            Methods.Add(method);
            if (method == "GetTask")
            {
                Assert.AreEqual("job", rpc.GetProperty("params").GetProperty("id").GetString());
            }
            var result = respond(Methods.Count);
            var body = JsonSerializer.Serialize(new
            {
                jsonrpc = "2.0", id = rpc.GetProperty("id"),
                result = JsonSerializer.SerializeToElement(result, result.GetType(), A2AJsonUtilities.DefaultOptions)
            });
            return new HttpResponseMessage
            {
                Content = streaming
                    ? new StringContent($"data: {body}\n\n", Encoding.UTF8, "text/event-stream")
                    : new StringContent(body, Encoding.UTF8, "application/json")
            };
        }

        private static HttpResponseMessage Json(AgentCard card) => new()
        {
            Content = new StringContent(JsonSerializer.Serialize(card, A2AJsonUtilities.DefaultOptions),
                Encoding.UTF8, "application/json")
        };
    }
}
