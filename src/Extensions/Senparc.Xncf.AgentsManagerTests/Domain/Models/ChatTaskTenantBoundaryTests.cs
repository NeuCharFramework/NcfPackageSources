using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Xncf.AgentsManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.AgentsManager.Models;

namespace Senparc.Xncf.AgentsManagerTests.Domain.Models;

[TestClass]
public class ChatTaskTenantBoundaryTests
{
    [TestMethod]
    public async Task ChatTasks_AreVisibleOnlyToTheCurrentTenantAndOwner()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        await using (var tenant11 = CreateContext(connection, 11))
        {
            await tenant11.Database.EnsureCreatedAsync();
            tenant11.ChatTasks.AddRange(
                CreateTask("tenant-11-owner-101", 101),
                CreateTask("tenant-11-owner-102", 102),
                CreateTask("tenant-11-deleted-owner-101", 101, flagged: true));
            await tenant11.SaveChangesAsync();
        }

        await using (var tenant22 = CreateContext(connection, 22))
        {
            tenant22.ChatTasks.Add(CreateTask("tenant-22-owner-101", 101));
            await tenant22.SaveChangesAsync();
        }

        await using (var tenant11Owner101 = CreateContext(connection, 11))
        {
            var visible = await tenant11Owner101.ChatTasks
                .Where(task => task.AdminUserId == 101)
                .ToListAsync();

            Assert.AreEqual(1, visible.Count);
            Assert.AreEqual("tenant-11-owner-101", visible[0].Name);
        }

        await using (var tenant11Owner102 = CreateContext(connection, 11))
        {
            var visible = await tenant11Owner102.ChatTasks
                .Where(task => task.AdminUserId == 102)
                .ToListAsync();

            Assert.AreEqual(1, visible.Count);
            Assert.AreEqual("tenant-11-owner-102", visible[0].Name);
        }

        await using (var tenant22Owner101 = CreateContext(connection, 22))
        {
            var visible = await tenant22Owner101.ChatTasks
                .Where(task => task.AdminUserId == 101)
                .ToListAsync();

            Assert.AreEqual(1, visible.Count);
            Assert.AreEqual("tenant-22-owner-101", visible[0].Name);
        }
    }

    private static AgentsManagerSenparcEntities_Sqlite CreateContext(
        SqliteConnection connection,
        int tenantId)
    {
        var options = new DbContextOptionsBuilder<AgentsManagerSenparcEntities_Sqlite>()
            .UseSqlite(connection)
            .Options;
        var context = new AgentsManagerSenparcEntities_Sqlite(options);
        context.SetMultiTenantEnable(true);
        context.TenantInfo = new RequestTenantInfo { Id = tenantId };
        context.TenantInfo.TryMatch(true);
        return context;
    }

    private static ChatTask CreateTask(string name, int adminUserId, bool flagged = false)
    {
        var task = new ChatTask(new ChatTaskDto
        {
            Name = name,
            ChatGroupId = 1,
            AiModelId = 2,
            AdminUserId = adminUserId,
            PromptCommand = "tenant-boundary-test",
            Description = "tenant-boundary-test",
            StartTime = DateTime.UtcNow,
            EndTime = DateTime.UtcNow,
            HookPlatform = HookPlatform.None
        });
        task.Flag = flagged;
        return task;
    }
}
