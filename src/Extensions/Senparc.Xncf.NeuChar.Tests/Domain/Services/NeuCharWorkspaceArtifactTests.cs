using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Senparc.Xncf.NeuChar.ACL;
using Senparc.Xncf.NeuChar.Domain.Models.DatabaseModel;
using Senparc.Xncf.NeuChar.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.NeuChar.Domain.Services;
using Senparc.Xncf.Workspace.Abstractions;

namespace Senparc.Xncf.NeuChar.Tests.Domain.Services;

[TestClass]
public class NeuCharWorkspaceArtifactTests
{
    [TestMethod]
    public async Task CollectWorkspaceArtifacts_ParsesWorkspaceAndToolResultChanges()
    {
        var session = new NeuCharSession("Workspace artifacts", 7, "ws_test");
        typeof(NeuCharSession).GetProperty("Id")!.SetValue(session, 42);

        var repository = new Mock<INeuCharSessionRepository>();
        repository.Setup(value => value.GetFirstOrDefaultObjectAsync(
                It.IsAny<Expression<Func<NeuCharSession, bool>>>(), It.IsAny<string[]>()))
            .ReturnsAsync((Expression<Func<NeuCharSession, bool>> predicate, string[] _) =>
                predicate.Compile()(session) ? session : null);

        var storage = new Mock<IWorkspaceStorage>();
        storage.Setup(value => value.GetFileInfoAsync(
                "ws_test", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, string path, CancellationToken _) =>
                new WorkspaceFileMetadata(path, false, 12, DateTime.UtcNow, DateTime.UtcNow, "etag-" + path));

        using var services = new ServiceCollection()
            .AddSingleton<IWorkspaceStorage>(storage.Object)
            .AddSingleton<NeuCharSessionService>(provider =>
                new NeuCharSessionService(repository.Object, provider))
            .BuildServiceProvider();
        var messages = new NeuCharMessageService(
            Mock.Of<INeuCharMessageRepository>(), services);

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

        var result = await messages.CollectWorkspaceArtifactsAsync(42, new NeuCharHarnessResult
        {
            TrajectoryEvents =
            [
                new NeuCharTrajectoryEventDto { EventType = "tool.result", PayloadJson = toolResult },
                new NeuCharTrajectoryEventDto { EventType = "workspace.change", PayloadJson = workspaceChange },
                new NeuCharTrajectoryEventDto { EventType = "workspace.change", PayloadJson = deletedChange }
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
}
