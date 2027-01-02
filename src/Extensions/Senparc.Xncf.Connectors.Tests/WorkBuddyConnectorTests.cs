/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WorkBuddyConnectorTests.cs
    File description: WorkBuddy Managed Agents connector tests

    Created by: Senparc - 20261222

----------------------------------------------------------------*/

using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Http;
using Senparc.Xncf.Connectors.Abstractions;
using Senparc.Xncf.WorkBuddy.Domain.Services;

namespace Senparc.Xncf.Connectors.Tests;

[TestClass]
public class WorkBuddyConnectorTests
{
    [TestMethod]
    public void DescriptorUsesWorkBuddyManagedAgentIdentity()
    {
        var connector = new WorkBuddyConnector(CreateService(new StubHandler()));

        var descriptor = connector.Describe();

        Assert.AreEqual(WorkBuddyConnector.ProviderKey, descriptor.Key);
        Assert.AreEqual("WorkBuddy", descriptor.Name);
        Assert.AreNotEqual(CodeBuddyConnector.ProviderKey, descriptor.Key);
        CollectionAssert.Contains(
            descriptor.Actions.Select(action => action.Key).ToArray(),
            "run-task");
        Assert.IsTrue(descriptor.Fields.Any(field => field.Key == "enterpriseId" && field.Required));
        Assert.IsTrue(descriptor.Fields.Any(field => field.Key == "agentId" && field.Required));
        Assert.AreEqual(
            ConnectorFieldKind.Secret,
            descriptor.Fields.Single(field => field.Key == "apiKey").Kind);
    }

    [TestMethod]
    public async Task RunTaskCreatesSessionAndUsesWorkBuddyAcp()
    {
        var handler = new StubHandler();
        var service = CreateService(handler);
        var options = new WorkBuddyEnterpriseConnectionOptions
        {
            Endpoint = "https://api.example.test",
            EnterpriseId = "enterprise",
            AgentId = "agent",
            ApiKey = "ck_test"
        };

        var result = await service.RunAsync(options, "Hello WorkBuddy");

        Assert.AreEqual("session-1", result.SessionId);
        Assert.AreEqual("Hello from WorkBuddy.", result.Output);
        Assert.AreEqual("end_turn", result.StopReason);
        Assert.IsTrue(result.CreatedSession);
        Assert.IsTrue(handler.Requests.Any(request =>
            request.Method == HttpMethod.Get
            && request.RequestUri?.AbsolutePath.EndsWith("/managedagent/sessions", StringComparison.Ordinal) == true));
        Assert.IsTrue(handler.Requests.Any(request =>
            request.Method == HttpMethod.Post
            && request.RequestUri?.AbsolutePath.EndsWith("/managedagent/agents/agent/sessions", StringComparison.Ordinal) == true
            && request.Headers.Contains("X-Api-Key")));
        Assert.IsTrue(handler.Requests.Any(request =>
            request.Method == HttpMethod.Post
            && request.RequestUri?.AbsolutePath.EndsWith("/managedagent/user-access-token", StringComparison.Ordinal) == true));
        Assert.IsTrue(handler.Requests.Any(request =>
            request.Method == HttpMethod.Get
            && request.RequestUri?.AbsolutePath.EndsWith("/v1/agents/acp", StringComparison.Ordinal) == true
            && request.Headers.Contains("X-Agent-Session-Id")));
        Assert.IsTrue(handler.Requests.Any(request =>
            request.Method == HttpMethod.Post
            && request.Headers.Contains("Acp-Connection-Id")));
        Assert.IsTrue(handler.Requests.Any(request => request.Method == HttpMethod.Delete));
    }

    private static WorkBuddyEnterpriseService CreateService(StubHandler handler) =>
        new(new StubHttpClientFactory(handler));

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests.Add(request);
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            if (request.Method == HttpMethod.Get && path.EndsWith("/managedagent/sessions", StringComparison.Ordinal))
            {
                return Task.FromResult(Json("""{"code":0,"data":{"sessions":[]},"msg":"OK"}"""));
            }

            if (request.Method == HttpMethod.Post
                && path.EndsWith("/managedagent/agents/agent/sessions", StringComparison.Ordinal))
            {
                return Task.FromResult(Json(
                    """{"code":0,"data":{"sessionId":"session-1","endpointSet":[{"endpointType":"PUBLIC","url":"https://agent.example.test"}]},"msg":"OK"}""",
                    HttpStatusCode.Created));
            }

            if (request.Method == HttpMethod.Post
                && path.EndsWith("/managedagent/user-access-token", StringComparison.Ordinal))
            {
                return Task.FromResult(Json("""{"code":0,"data":{"accessToken":"user-token","expiresIn":3600},"msg":"OK"}"""));
            }

            if (request.Method == HttpMethod.Get && path.EndsWith("/v1/agents/acp", StringComparison.Ordinal))
            {
                var response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        """
                        data: {"jsonrpc":"2.0","id":1,"result":{}}

                        data: {"jsonrpc":"2.0","id":2,"result":{}}

                        data: {"jsonrpc":"2.0","method":"session/update","params":{"sessionId":"session-1","update":{"sessionUpdate":"agent_message_chunk","content":{"type":"text","text":"Hello from WorkBuddy."}}}}

                        data: {"jsonrpc":"2.0","id":3,"result":{"stopReason":"end_turn"}}

                        data: [DONE]

                        """,
                        Encoding.UTF8,
                        "text/event-stream")
                };
                response.Headers.Add("Acp-Connection-Id", "connection-1");
                return Task.FromResult(response);
            }

            if (request.Method == HttpMethod.Post && path.EndsWith("/v1/agents/acp", StringComparison.Ordinal))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted));
            }

            if (request.Method == HttpMethod.Delete && path.EndsWith("/v1/agents/acp", StringComparison.Ordinal))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        private static HttpResponseMessage Json(string content, HttpStatusCode statusCode = HttpStatusCode.OK) =>
            new(statusCode)
            {
                Content = new StringContent(content, Encoding.UTF8, "application/json")
            };
    }
}
