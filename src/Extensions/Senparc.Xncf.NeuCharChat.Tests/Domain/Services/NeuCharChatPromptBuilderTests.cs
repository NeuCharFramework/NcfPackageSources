using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;
using Senparc.Xncf.NeuCharChat.Domain.Services;

namespace Senparc.Xncf.NeuCharChat.Tests.Domain.Services;

[TestClass]
public class NeuCharChatPromptBuilderTests
{
    [TestMethod]
    public void BuildUserPrompt_BoundsHistoryAndCurrentMessage()
    {
        var messages = new[]
        {
            new NeuCharChatMessage(1, ChatMessageRoleType.User, new string('h', 10_000), 1),
            new NeuCharChatMessage(1, ChatMessageRoleType.Assistant, new string('a', 10_000), 2)
        };

        var prompt = NeuCharChatPromptBuilder.BuildUserPrompt(messages, new string('c', 10_000));

        Assert.IsTrue(prompt.Length <= NeuCharChatPromptBuilder.MaxUserPromptCharacters);
        StringAssert.Contains(prompt, "[较早对话已省略]");
        StringAssert.Contains(prompt, "[内容已截断]");
        StringAssert.Contains(prompt, new string('c', 100));
    }

    [TestMethod]
    public void BuildUserPrompt_UsesOnlyLatestTwelveHistoryMessages()
    {
        var messages = Enumerable.Range(1, 13)
            .Select(sequence => new NeuCharChatMessage(1, ChatMessageRoleType.User, $"message-{sequence}", sequence))
            .ToArray();

        var prompt = NeuCharChatPromptBuilder.BuildUserPrompt(messages, "current");

        Assert.IsFalse(prompt.Contains("message-1\n", StringComparison.Ordinal));
        StringAssert.Contains(prompt, "message-2");
        StringAssert.Contains(prompt, "message-13");
        StringAssert.Contains(prompt, "[用户当前问题] current");
    }
}
