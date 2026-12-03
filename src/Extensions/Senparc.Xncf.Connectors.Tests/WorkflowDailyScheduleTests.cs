/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WorkflowDailyScheduleTests.cs
    File description: daily fixed-time Workflow schedule tests

    Created by: Senparc - 20261203

----------------------------------------------------------------*/

using Senparc.Xncf.NeuCharWorkflow.Domain.Services;

namespace Senparc.Xncf.Connectors.Tests;

[TestClass]
public class WorkflowDailyScheduleTests
{
    [TestMethod]
    public void DailyScheduleUsesConfiguredIanaTimeZone()
    {
        var fromUtc = new DateTime(2026, 12, 2, 23, 0, 0, DateTimeKind.Utc);
        const string config = """
            {"scheduleMode":"daily","dailyHour":9,"dailyMinute":30,"timeZone":"Asia/Shanghai"}
            """;

        var next = NeuCharWorkflowEngine.CalculateNextRun("interval", config, fromUtc);

        Assert.AreEqual(new DateTime(2026, 12, 3, 1, 30, 0, DateTimeKind.Utc), next);
    }

    [TestMethod]
    public void DailyScheduleAdvancesToNextDayAfterTargetTime()
    {
        var fromUtc = new DateTime(2026, 12, 3, 2, 0, 0, DateTimeKind.Utc);
        const string config = """
            {"scheduleMode":"daily","dailyHour":9,"dailyMinute":0,"timeZone":"Asia/Shanghai"}
            """;

        var next = NeuCharWorkflowEngine.CalculateNextRun("interval", config, fromUtc);

        Assert.AreEqual(new DateTime(2026, 12, 4, 1, 0, 0, DateTimeKind.Utc), next);
    }

    [TestMethod]
    public void DailyScheduleAdvancesPastDaylightSavingGap()
    {
        var fromUtc = new DateTime(2026, 3, 7, 12, 0, 0, DateTimeKind.Utc);
        const string config = """
            {"scheduleMode":"daily","dailyHour":2,"dailyMinute":30,"timeZone":"America/New_York"}
            """;

        var next = NeuCharWorkflowEngine.CalculateNextRun("interval", config, fromUtc);

        Assert.AreEqual(new DateTime(2026, 3, 8, 7, 0, 0, DateTimeKind.Utc), next);
    }
}
