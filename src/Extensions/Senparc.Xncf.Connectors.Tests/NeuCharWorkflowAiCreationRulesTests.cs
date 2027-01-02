/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: NeuCharWorkflowAiCreationRulesTests.cs
    File description: AI Workflow creation trigger and daily-schedule rules

----------------------------------------------------------------*/

using Senparc.Xncf.NeuCharWorkflow.Domain.Services;

namespace Senparc.Xncf.Connectors.Tests;

[TestClass]
public class NeuCharWorkflowAiCreationRulesTests
{
    [TestMethod]
    public void ManualTriggerRemainsAllowed()
    {
        var result = NeuCharWorkflowAiCreationRules.NormalizeTrigger("manual", null);

        Assert.IsTrue(result.Success, result.ErrorMessage);
        Assert.AreEqual("manual", result.TriggerType);
        Assert.AreEqual("manual-trigger", result.TriggerNodeType);
        Assert.AreEqual("{}", result.TriggerConfigJson);
    }

    [TestMethod]
    public void DailyIntervalTriggerRequiresFixedTimeAndTimeZone()
    {
        var result = NeuCharWorkflowAiCreationRules.NormalizeTrigger(
            "interval",
            """{"scheduleMode":"daily","dailyHour":9,"dailyMinute":30,"timeZone":"Asia/Shanghai"}""");

        Assert.IsTrue(result.Success, result.ErrorMessage);
        Assert.AreEqual("interval", result.TriggerType);
        Assert.AreEqual("interval-trigger", result.TriggerNodeType);
        StringAssert.Contains(result.TriggerConfigJson, "\"scheduleMode\":\"daily\"");
        StringAssert.Contains(result.TriggerConfigJson, "\"dailyHour\":9");
        StringAssert.Contains(result.TriggerConfigJson, "\"dailyMinute\":30");
        StringAssert.Contains(result.TriggerConfigJson, "Asia/Shanghai");
    }

    [TestMethod]
    public void IntervalSecondsAreRejectedForAiCreatedWorkflows()
    {
        var result = NeuCharWorkflowAiCreationRules.NormalizeTrigger(
            "interval",
            """{"scheduleMode":"interval","intervalSeconds":300}""");

        Assert.IsFalse(result.Success);
        Assert.AreEqual("daily-schedule-required", result.ErrorCode);
    }

    [TestMethod]
    public void WebhookAndChatTriggersStayBlocked()
    {
        Assert.IsFalse(NeuCharWorkflowAiCreationRules.NormalizeTrigger("webhook", "{}").Success);
        Assert.IsFalse(NeuCharWorkflowAiCreationRules.NormalizeTrigger("chat", "{}").Success);
    }

    [TestMethod]
    public void AllowedNodeTypesIncludeIntervalTriggerAndExcludeHumanInput()
    {
        Assert.IsTrue(NeuCharWorkflowAiCreationRules.AllowedNodeTypes.Contains("interval-trigger"));
        Assert.IsTrue(NeuCharWorkflowAiCreationRules.AllowedNodeTypes.Contains("manual-trigger"));
        Assert.IsFalse(NeuCharWorkflowAiCreationRules.AllowedNodeTypes.Contains("human-input"));
        CollectionAssert.AreEquivalent(
            new[] { "manual", "interval" },
            NeuCharWorkflowAiCreationRules.AllowedTriggerTypes.ToArray());
    }
}
