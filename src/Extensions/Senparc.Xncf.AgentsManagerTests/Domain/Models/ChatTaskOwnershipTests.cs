using Senparc.Xncf.AgentsManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Domain.Models.DatabaseModel.Dto;

namespace Senparc.Xncf.AgentsManagerTests.Domain.Models;

[TestClass]
public class ChatTaskOwnershipTests
{
    [TestMethod]
    public void ChatTask_CopiesAdminUserIdFromDto()
    {
        var task = new ChatTask(new ChatTaskDto
        {
            Name = "owner-check",
            ChatGroupId = 1,
            AiModelId = 2,
            AdminUserId = 42,
            PromptCommand = "test",
            Description = "test",
            StartTime = DateTime.UtcNow,
            EndTime = DateTime.UtcNow,
            HookPlatform = HookPlatform.None
        });

        Assert.AreEqual(42, task.AdminUserId);
    }

    [TestMethod]
    public void ChatTask_DefaultOwnerIsZeroForLegacyOrSystemTasks()
    {
        var task = new ChatTask(new ChatTaskDto
        {
            Name = "legacy-check",
            ChatGroupId = 1,
            AiModelId = 2,
            PromptCommand = "test",
            Description = "test",
            StartTime = DateTime.UtcNow,
            EndTime = DateTime.UtcNow,
            HookPlatform = HookPlatform.None
        });

        Assert.AreEqual(0, task.AdminUserId);
    }
}
