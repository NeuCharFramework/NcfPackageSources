using Senparc.Xncf.AIKernel.Domain.Models.Usage;
using Senparc.Xncf.NeuCharChat.Domain.Services;

namespace Senparc.Xncf.NeuCharChat.Tests.Domain.Services;

[TestClass]
public class NeuCharChatTokenUsageTests
{
    [TestMethod]
    public void AddUsage_SumsAllCompletedInvocations()
    {
        var total = AITokenUsageSnapshot.Empty;

        NeuCharChatAiService.AddUsage(total, new AITokenUsageSnapshot
        {
            InputTokens = 120,
            OutputTokens = 30,
            TotalTokens = 150,
            CachedInputTokens = 10
        });
        NeuCharChatAiService.AddUsage(total, new AITokenUsageSnapshot
        {
            InputTokens = 240,
            OutputTokens = 60,
            TotalTokens = 300,
            ReasoningTokens = 12
        });

        Assert.AreEqual(360, total.InputTokens);
        Assert.AreEqual(90, total.OutputTokens);
        Assert.AreEqual(450, total.TotalTokens);
        Assert.AreEqual(10, total.CachedInputTokens);
        Assert.AreEqual(12, total.ReasoningTokens);
    }
}
