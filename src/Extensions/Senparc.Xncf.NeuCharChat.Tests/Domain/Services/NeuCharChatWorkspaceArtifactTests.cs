using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Senparc.Xncf.NeuCharChat.ACL;
using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;
using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.NeuCharChat.Domain.Services;
using Senparc.Xncf.Workspace.Abstractions;

namespace Senparc.Xncf.NeuCharChat.Tests.Domain.Services;

[TestClass]
public class NeuCharChatWorkspaceArtifactTests
{
    [TestMethod]
    public async Task CollectWorkspaceArtifacts_ParsesWorkspaceAndToolResultChanges()
    {
        var session = new NeuCharChatSession("Workspace artifacts", 7, "ws_test");
        typeof(NeuCharChatSession).GetProperty("Id")!.SetValue(session, 42);

        var repository = new Mock<INeuCharChatSessionRepository>();
        repository.Setup(value => value.GetFirstOrDefaultObjectAsync(
                It.IsAny<Expression<Func<NeuCharChatSession, bool>>>(), It.IsAny<string[]>()))
            .ReturnsAsync((Expression<Func<NeuCharChatSession, bool>> predicate, string[] _) =>
                predicate.Compile()(session) ? session : null);

        var storage = new Mock<IWorkspaceStorage>();
        storage.Setup(value => value.GetFileInfoAsync(
                "ws_test", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, string path, CancellationToken _) =>
                new WorkspaceFileMetadata(path, false, 12, DateTime.UtcNow, DateTime.UtcNow, "etag-" + path));

        using var services = new ServiceCollection()
            .AddSingleton<IWorkspaceStorage>(storage.Object)
            .AddSingleton<NeuCharChatSessionService>(provider =>
                new NeuCharChatSessionService(repository.Object, provider))
            .BuildServiceProvider();
        var messages = new NeuCharChatMessageService(
            Mock.Of<INeuCharChatMessageRepository>(), services);

        var toolResult = JsonSerializer.Serialize(new
        {
            CallId = "call-1",
            Result = JsonSerializer.Serialize(new
            {
                success = true,
                change = new { path = "output/changed.txt", changeType = "modified" }
            })
        });
        var workspaceChange = JsonSerializer.Serialize(new
        {
            CallId = "call-2",
            change = new { path = "output/new.txt", changeType = "added" }
        });
        var deletedChange = JsonSerializer.Serialize(new
        {
            change = new { path = "output/old.txt", changeType = "deleted" }
        });

        var result = await messages.CollectWorkspaceArtifactsAsync(42, new NeuCharChatHarnessResult
        {
            TrajectoryEvents =
            [
                new NeuCharChatTrajectoryEventDto { EventType = "tool.result", PayloadJson = toolResult },
                new NeuCharChatTrajectoryEventDto { EventType = "workspace.change", PayloadJson = workspaceChange },
                new NeuCharChatTrajectoryEventDto { EventType = "workspace.change", PayloadJson = deletedChange }
            ]
        });

        Assert.AreEqual(3, result.Count);
        CollectionAssert.AreEquivalent(
            new[] { "output/changed.txt", "output/new.txt", "output/old.txt" },
            result.Select(item => item.RelativePath).ToArray());
        Assert.AreEqual("changed", result.Single(item => item.RelativePath == "output/changed.txt").ChangeType);
        Assert.AreEqual("created", result.Single(item => item.RelativePath == "output/new.txt").ChangeType);
        Assert.AreEqual("deleted", result.Single(item => item.RelativePath == "output/old.txt").ChangeType);
        Assert.IsTrue(result.All(item => item.IsWorkspaceArtifact));
    }

    [TestMethod]
    public async Task CollectWorkspaceArtifacts_ParsesCommandChangesWithRelativePath()
    {
        var session = new NeuCharChatSession("Workspace command artifacts", 7, "ws_test");
        typeof(NeuCharChatSession).GetProperty("Id")!.SetValue(session, 42);

        var repository = new Mock<INeuCharChatSessionRepository>();
        repository.Setup(value => value.GetFirstOrDefaultObjectAsync(
                It.IsAny<Expression<Func<NeuCharChatSession, bool>>>(), It.IsAny<string[]>()))
            .ReturnsAsync((Expression<Func<NeuCharChatSession, bool>> predicate, string[] _) =>
                predicate.Compile()(session) ? session : null);

        var storage = new Mock<IWorkspaceStorage>();
        storage.Setup(value => value.GetFileInfoAsync(
                "ws_test", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, string path, CancellationToken _) =>
                new WorkspaceFileMetadata(path, false, 12, DateTime.UtcNow, DateTime.UtcNow, "etag-" + path));

        using var services = new ServiceCollection()
            .AddSingleton<IWorkspaceStorage>(storage.Object)
            .AddSingleton<NeuCharChatSessionService>(provider =>
                new NeuCharChatSessionService(repository.Object, provider))
            .BuildServiceProvider();
        var messages = new NeuCharChatMessageService(
            Mock.Of<INeuCharChatMessageRepository>(), services);

        var commandResult = JsonSerializer.Serialize(new
        {
            CallId = "python-call",
            Result = JsonSerializer.Serialize(new
            {
                ExitCode = 0,
                Changes = new[]
                {
                    new { RelativePath = "output/generated.docx", ChangeType = "created" },
                    new { RelativePath = "output/summary.md", ChangeType = "created" }
                }
            })
        });

        var result = await messages.CollectWorkspaceArtifactsAsync(42, new NeuCharChatHarnessResult
        {
            TrajectoryEvents =
            [
                new NeuCharChatTrajectoryEventDto
                {
                    EventType = "tool.result",
                    PayloadJson = commandResult
                }
            ]
        });

        CollectionAssert.AreEquivalent(
            new[] { "output/generated.docx", "output/summary.md" },
            result.Select(item => item.RelativePath).ToArray());
    }
}
