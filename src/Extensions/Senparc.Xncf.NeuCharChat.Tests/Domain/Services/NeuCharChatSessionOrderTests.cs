using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Senparc.Xncf.NeuCharChat.ACL;
using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;
using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.NeuCharChat.Domain.Services;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Core.MultiTenant;

namespace Senparc.Xncf.NeuCharChat.Tests.Domain.Services;

[TestClass]
public class NeuCharChatSessionOrderTests
{
    [TestMethod]
    public async Task Reorder_PersistsFullGroupWithoutChangingActivity_AndSurvivesNewContext()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateContext(connection, 11);
        await db.Database.EnsureCreatedAsync();
        using var provider = new ServiceCollection().BuildServiceProvider();
        var service = CreateService(db, provider);
        var first = await service.CreateSessionAsync("first", 12, "alpha");
        var second = await service.CreateSessionAsync("second", 12, "alpha");
        var third = await service.CreateSessionAsync("third", 12, "alpha");
        first.SetSortOrder(0);
        second.SetSortOrder(1);
        third.SetSortOrder(2);
        var unrelated = await service.CreateSessionAsync("unrelated", 12, "beta");
        await db.SaveChangesAsync();
        var lastActivity = first.LastMessageTime;
        var updateTime = first.LastUpdateTime;

        var reordered = await service.ReorderSessionAsync(12, first.Id, third.Id, true);
        CollectionAssert.AreEqual(new[] { second.Id, third.Id, first.Id }, reordered.Select(s => s.Id).ToArray());
        CollectionAssert.AreEqual(new int?[] { 0, 1, 2 }, reordered.Select(s => s.SortOrder).ToArray());
        Assert.AreEqual(lastActivity, first.LastMessageTime);
        Assert.AreEqual(updateTime, first.LastUpdateTime);
        Assert.IsNull(unrelated.SortOrder);
        Assert.AreEqual(2, NeuCharChatSessionDto.CreateFromEntity(first).SortOrder);

        await using var reopened = CreateContext(connection, 11);
        var stored = await reopened.Sessions.Where(s => s.WorkspaceId == "alpha").OrderBy(s => s.SortOrder).ToListAsync();
        CollectionAssert.AreEqual(reordered.Select(s => s.Id).ToArray(), stored.Select(s => s.Id).ToArray());
        var newService = CreateService(reopened, provider);
        var before = await newService.ReorderSessionAsync(12, first.Id, second.Id, false);
        CollectionAssert.AreEqual(new[] { first.Id, second.Id, third.Id }, before.Select(s => s.Id).ToArray());
    }

    [TestMethod]
    public async Task Reorder_RejectsOtherUsersTenantsGroupsAndInactiveSessions_WithoutPartialWrites()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateContext(connection, 11);
        await db.Database.EnsureCreatedAsync();
        using var provider = new ServiceCollection().BuildServiceProvider();
        var service = CreateService(db, provider);
        var source = await service.CreateSessionAsync("source", 12, "alpha");
        var target = await service.CreateSessionAsync("target", 12, "alpha");
        var otherUser = await service.CreateSessionAsync("other-user", 13, "alpha");
        var otherGroup = await service.CreateSessionAsync("other-group", 12, "beta");
        var archived = await service.CreateSessionAsync("archived", 12, "alpha");
        var deleted = await service.CreateSessionAsync("deleted", 12, "alpha");
        var flagged = await service.CreateSessionAsync("flagged", 12, "alpha");
        archived.Archive();
        deleted.Delete();
        flagged.Flag = true;
        await db.SaveChangesAsync();
        await using var tenant = CreateContext(connection, 22);
        var otherTenant = await CreateService(tenant, provider).CreateSessionAsync("other-tenant", 12, "alpha");

        foreach (var targetId in new[] { source.Id, otherUser.Id, otherGroup.Id, archived.Id, deleted.Id, flagged.Id, otherTenant.Id, int.MaxValue })
            await Assert.ThrowsExceptionAsync<NcfExceptionBase>(() => service.ReorderSessionAsync(12, source.Id, targetId, true));
        await Assert.ThrowsExceptionAsync<NcfExceptionBase>(() => service.ReorderSessionAsync(0, source.Id, target.Id, false));
        Assert.IsFalse(await db.Sessions.AnyAsync(s => s.SortOrder != null));
    }

    [TestMethod]
    public async Task Reorder_SupportsSessionsWithoutWorkspace_AndKeepsNewSessionsAfterManualOrder()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateContext(connection, 11);
        await db.Database.EnsureCreatedAsync();
        using var provider = new ServiceCollection().BuildServiceProvider();
        var service = CreateService(db, provider);
        var first = await service.CreateSessionAsync("first", 12);
        var second = await service.CreateSessionAsync("second", 12);
        await service.ReorderSessionAsync(12, first.Id, second.Id, false);
        var newest = await service.CreateSessionAsync("newest", 12);
        Assert.IsNull(newest.SortOrder);
        var reordered = await service.ReorderSessionAsync(12, newest.Id, second.Id, false);
        CollectionAssert.AreEqual(new[] { first.Id, newest.Id, second.Id }, reordered.Select(s => s.Id).ToArray());
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => first.SetSortOrder(-1));
    }

    [TestMethod]
    public async Task WorkspaceCapabilities_CanBeUpdatedAfterSessionCreationAndPersisted()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = CreateContext(connection, 11);
        await db.Database.EnsureCreatedAsync();
        using var provider = new ServiceCollection().BuildServiceProvider();
        var service = CreateService(db, provider);
        var session = await service.CreateSessionAsync("existing", 12, "alpha");
        Assert.IsFalse(session.WorkspaceWriteEnabled);
        Assert.IsFalse(session.WorkspaceCliEnabled);

        var updated = await service.UpdateWorkspaceCapabilitiesAsync(session.Id, 12, true, true);
        Assert.IsNotNull(updated);
        Assert.IsTrue(updated.WorkspaceWriteEnabled);
        Assert.IsTrue(updated.WorkspaceCliEnabled);

        await using var reopened = CreateContext(connection, 11);
        var stored = await reopened.Sessions.SingleAsync(item => item.Id == session.Id);
        Assert.IsTrue(stored.WorkspaceWriteEnabled);
        Assert.IsTrue(stored.WorkspaceCliEnabled);
        Assert.IsNull(await CreateService(reopened, provider)
            .UpdateWorkspaceCapabilitiesAsync(session.Id, 13, false, false));
    }

    private static SessionContext CreateContext(SqliteConnection connection, int tenantId)
    {
        EntitySetKeys.TryLoadSetInfo(typeof(SessionContext));
        return new SessionContext(new DbContextOptionsBuilder().UseSqlite(connection).Options, tenantId);
    }

    private static NeuCharChatSessionService CreateService(SessionContext db, IServiceProvider provider) =>
        new(new NeuCharChatSessionRepository(new SessionDbData(db)), provider);

    private sealed class SessionContext : SenparcEntitiesDbContextBase
    {
        public DbSet<NeuCharChatSession> Sessions => Set<NeuCharChatSession>();

        public SessionContext(DbContextOptions options, int tenantId) : base(options, null!)
        {
            SetMultiTenantEnable(true);
            TenantInfo = new RequestTenantInfo { Id = tenantId };
            TenantInfo.TryMatch(true);
        }
    }

    private sealed class SessionDbData(DbContext context) : NcfDbData
    {
        public override DbContext BaseDataContext => context;
        public override void CloseConnection() { }
    }
}
