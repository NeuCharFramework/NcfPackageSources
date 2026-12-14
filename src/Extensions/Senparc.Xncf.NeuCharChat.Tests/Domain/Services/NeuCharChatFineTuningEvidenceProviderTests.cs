using Microsoft.Extensions.DependencyInjection;
using Senparc.Xncf.AIKernel.Abstractions.Training;
using Senparc.Xncf.AIKernel.Domain.Models.FineTuning;
using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;
using Senparc.Xncf.NeuCharChat.Domain.Services;

namespace Senparc.Xncf.NeuCharChat.Tests.Domain.Services;

[TestClass]
public class NeuCharChatFineTuningEvidenceProviderTests : TestBase
{
    [TestMethod]
    public async Task CaptureAsync_UsesOnlyExplicitlyLikedRepliesInOwnerWorkspace()
    {
        const int ownerId = 211;
        var sessionService = base._serviceProvider.GetRequiredService<NeuCharChatSessionService>();
        var messageService = base._serviceProvider.GetRequiredService<NeuCharChatMessageService>();
        var provider = base._serviceProvider.GetRequiredService<IFineTuningBehaviorEvidenceProvider>();
        var session = await sessionService.CreateSessionAsync("fine-tuning evidence", ownerId, "workspace-a");

        await messageService.AddMessageAsync(session.Id, ChatMessageRoleType.User, "approved question");
        var approved = await messageService.AddMessageAsync(
            session.Id, ChatMessageRoleType.Assistant, "approved answer");
        await messageService.SetMessageFeedbackAsync(approved.Id, ownerId, MessageFeedbackType.Like);

        await messageService.AddMessageAsync(session.Id, ChatMessageRoleType.User, "unlabeled question");
        await messageService.AddMessageAsync(session.Id, ChatMessageRoleType.Assistant, "unlabeled answer");

        var snapshot = await provider.CaptureAsync(new FineTuningBehaviorEvidenceRequest(
            session.TenantId,
            ownerId,
            "workspace-a",
            "revision-1"));

        Assert.AreEqual(1, snapshot.Examples.Count);
        Assert.AreEqual(FineTuningEvidenceApproval.UserApproved, snapshot.Examples[0].Approval);
        Assert.AreEqual("approved question", snapshot.Examples[0].UserContent);
        Assert.AreEqual("approved answer", snapshot.Examples[0].AssistantContent);
    }

    [TestMethod]
    public async Task TrainingSource_ProjectsChatFeedbackIntoModuleNeutralContracts()
    {
        const int ownerId = 212;
        var sessionService = base._serviceProvider.GetRequiredService<NeuCharChatSessionService>();
        var messageService = base._serviceProvider.GetRequiredService<NeuCharChatMessageService>();
        var provider = base._serviceProvider.GetRequiredService<ITrainingEvidenceSource>();
        var session = await sessionService.CreateSessionAsync("training source", ownerId, "workspace-b");

        await messageService.AddMessageAsync(session.Id, ChatMessageRoleType.User, "question");
        var answer = await messageService.AddMessageAsync(session.Id, ChatMessageRoleType.Assistant, "answer");
        await messageService.SetMessageFeedbackAsync(answer.Id, ownerId, MessageFeedbackType.Like);

        var snapshot = await provider.CaptureAsync(new TrainingCaptureRequest(
            new TrainingScope(session.TenantId, ownerId, "workspace-b", "revision-1")));

        Assert.AreEqual("neuchar-chat-feedback", provider.ProviderKey);
        Assert.AreEqual(1, snapshot.Items.Count);
        Assert.AreEqual(TrainingEvidenceKind.Conversation, snapshot.Items[0].Kind);
        Assert.AreEqual(TrainingFeedbackKind.Like, snapshot.Feedback[0].Kind);
        Assert.AreEqual("answer", snapshot.Items[0].Response);
    }
}
