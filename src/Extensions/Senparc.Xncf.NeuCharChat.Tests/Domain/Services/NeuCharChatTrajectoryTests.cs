using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;
using Senparc.Xncf.NeuCharChat.Domain.Services;

namespace Senparc.Xncf.NeuCharChat.Tests.Domain.Services;

[TestClass]
public class NeuCharChatTrajectoryTests
{
    [TestMethod]
    public void Trajectory_ShouldAdvanceAndPersistLifecycleState()
    {
        var trajectory = new NeuCharChatTrajectory(
            sessionId: 7,
            userId: 11,
            title: "部署任务",
            mode: NeuCharChatMode.Harness,
            modelIdentifier: "test-model");

        Assert.AreEqual(1, trajectory.NextSequence());
        trajectory.MarkSequence(3);
        trajectory.SetSessionState("{\"state\":true}");
        trajectory.WaitForApproval();

        Assert.AreEqual(3, trajectory.LastSequence);
        Assert.AreEqual(NeuCharChatTrajectoryStatus.WaitingForApproval, trajectory.Status);
        Assert.AreEqual("{\"state\":true}", trajectory.SessionStateJson);

        trajectory.Complete();
        Assert.AreEqual(NeuCharChatTrajectoryStatus.Completed, trajectory.Status);
        Assert.IsNotNull(trajectory.FinishedAt);
    }

    [TestMethod]
    public void Trajectory_ShouldKeepForkLineage()
    {
        var branch = new NeuCharChatTrajectory(
            sessionId: 7,
            userId: 11,
            title: "分叉任务",
            mode: NeuCharChatMode.Harness,
            parentTrajectoryId: 20,
            forkFromSequence: 8);

        Assert.AreEqual(20, branch.ParentTrajectoryId);
        Assert.AreEqual(8, branch.ForkFromSequence);
        Assert.AreEqual(NeuCharChatTrajectoryStatus.Running, branch.Status);
    }

    [TestMethod]
    public void AssistantMessage_ShouldKeepTrajectoryAssociation()
    {
        var message = new NeuCharChatMessage(
            sessionId: 7,
            roleType: ChatMessageRoleType.Assistant,
            content: "结果",
            sequence: 4,
            modelIdentifier: "test-model",
            trajectoryId: 20,
            trajectorySequence: 12);

        Assert.AreEqual(20, message.TrajectoryId);
        Assert.AreEqual(12, message.TrajectorySequence);
    }

    [TestMethod]
    public void CollapseAssistantTextChunks_ShouldMergeAdjacentAssistantAndReasoningChunks()
    {
        var events = new[]
        {
            new NeuCharChatTrajectoryEventDto
            {
                Id = 1,
                Sequence = 1,
                EventType = "assistant.text",
                Content = "正在",
                OccurredAt = DateTime.Parse("2026-09-15T10:00:00")
            },
            new NeuCharChatTrajectoryEventDto
            {
                Id = 2,
                Sequence = 2,
                EventType = "TextContent",
                Content = "TextContent",
                PayloadJson = "{\"Text\":\"TextContent\"}"
            },
            new NeuCharChatTrajectoryEventDto
            {
                Id = 3,
                Sequence = 3,
                EventType = "assistant.text",
                Content = "整理工具结果",
                OccurredAt = DateTime.Parse("2026-09-15T10:00:01")
            },
            new NeuCharChatTrajectoryEventDto
            {
                Id = 4,
                Sequence = 4,
                EventType = "tool.call",
                Name = "InspectDatabase"
            },
            new NeuCharChatTrajectoryEventDto
            {
                Id = 5,
                Sequence = 5,
                EventType = "TextContent",
                Content = "重复文本"
            },
            new NeuCharChatTrajectoryEventDto
            {
                Id = 6,
                Sequence = 6,
                EventType = "TextReasoningContent",
                PayloadJson = "{\"$type\":\"reasoning\",\"Text\":\"The\"}"
            },
            new NeuCharChatTrajectoryEventDto
            {
                Id = 7,
                Sequence = 7,
                EventType = "TextReasoningContent",
                PayloadJson = "{\"$type\":\"reasoning\",\"Text\":\" user\"}"
            }
        };

        var collapsed = NeuCharChatTrajectoryEventDto.CollapseAssistantTextChunks(events);

        Assert.AreEqual(3, collapsed.Count);
        Assert.AreEqual("正在整理工具结果", collapsed[0].Content);
        Assert.AreEqual("tool.call", collapsed[1].EventType);
        Assert.AreEqual("The user", collapsed[2].Content);
        Assert.AreEqual("{\"$type\":\"reasoning\",\"Text\":\" user\"}", collapsed[2].PayloadJson);
    }
}
