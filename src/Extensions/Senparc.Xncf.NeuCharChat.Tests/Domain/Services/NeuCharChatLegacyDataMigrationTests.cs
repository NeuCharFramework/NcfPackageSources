using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Senparc.Xncf.NeuCharChat.Domain.Services;

namespace Senparc.Xncf.NeuCharChat.Tests.Domain.Services;

[TestClass]
public class NeuCharChatLegacyDataMigrationTests
{
    [TestMethod]
    public async Task ExistingLegacySessionRowsAreCopiedAndTheOperationIsIdempotent()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new DbContext(new DbContextOptionsBuilder<DbContext>()
            .UseSqlite(connection)
            .Options);

        const string columns = """
            Id INTEGER PRIMARY KEY,
            Title TEXT NOT NULL,
            UserId INTEGER NOT NULL,
            Status INTEGER NOT NULL,
            LastMessageTime TEXT NOT NULL,
            WorkspaceId TEXT NULL,
            WorkspaceWriteEnabled INTEGER NOT NULL,
            WorkspaceCliEnabled INTEGER NOT NULL,
            SortOrder INTEGER NULL,
            HasUnread INTEGER NOT NULL,
            Flag INTEGER NOT NULL,
            AddTime TEXT NOT NULL,
            LastUpdateTime TEXT NOT NULL,
            TenantId INTEGER NOT NULL,
            AdminRemark TEXT NULL,
            Remark TEXT NULL
            """;
        await db.Database.ExecuteSqlRawAsync(
            $"CREATE TABLE \"ADMIN_AdminChatSession\" ({columns});");
        await db.Database.ExecuteSqlRawAsync(
            $"CREATE TABLE \"NEUCHARCHAT_NeuCharChatSession\" ({columns});");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO "ADMIN_AdminChatSession"
            (Id, Title, UserId, Status, LastMessageTime, WorkspaceId,
             WorkspaceWriteEnabled, WorkspaceCliEnabled, SortOrder, HasUnread,
             Flag, AddTime, LastUpdateTime, TenantId, AdminRemark, Remark)
            VALUES (7, 'legacy', 12, 0, '2026-11-28', NULL, 0, 0, NULL, 0,
                    0, '2026-11-28', '2026-11-28', 0, NULL, NULL);
            """);

        await NeuCharChatLegacyDataMigration.TryMigrateAsync(db);
        await NeuCharChatLegacyDataMigration.TryMigrateAsync(db);

        var row = await db.Database.SqlQueryRaw<string>(
                "SELECT Title AS Value FROM \"NEUCHARCHAT_NeuCharChatSession\" WHERE Id = 7")
            .SingleAsync();
        Assert.AreEqual("legacy", row);
    }
}
