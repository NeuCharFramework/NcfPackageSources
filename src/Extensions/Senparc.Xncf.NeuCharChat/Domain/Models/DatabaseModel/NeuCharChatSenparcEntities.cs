/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatSenparcEntities.cs
    File description: Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel related implementation

    Created by: Senparc - 20261128

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261218
    Change description: Map persisted Chat Connector selections as large text.

    Modified by: Senparc - 20261217
    Change description: Map persisted Chat FunctionRender selections as large text.

    Modified by: Senparc - 20261218
    Change description: v1.2.0-preview.9 Add FunctionRender and Connector selections to Chat sessions.

    Modified by: Senparc - 20261227
    Change description: v1.2.0-preview.9 Extend Senparc.Xncf.NeuCharChat capabilities and integration behavior.

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.XncfBase.Database;
using System;

namespace Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;

public class NeuCharChatSenparcEntities : XncfDatabaseDbContext
{
    public NeuCharChatSenparcEntities(DbContextOptions dbContextOptions) : base(dbContextOptions)
    {
    }

    public DbSet<NeuCharChatSession> NeuCharChatSessions { get; set; }
    public DbSet<NeuCharChatMemoryState> NeuCharChatMemoryStates { get; set; }
    public DbSet<NeuCharChatMessage> NeuCharChatMessages { get; set; }
    public DbSet<NeuCharChatSessionModule> NeuCharChatSessionModules { get; set; }
    public DbSet<NeuCharChatSessionWorkflow> NeuCharChatSessionWorkflows { get; set; }
    public DbSet<NeuCharChatTrajectory> NeuCharChatTrajectories { get; set; }
    public DbSet<NeuCharChatTrajectoryEvent> NeuCharChatTrajectoryEvents { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<NeuCharChatSessionWorkflow>()
            .HasIndex(item => new { item.SessionId, item.WorkflowId })
            .IsUnique();
        modelBuilder.Entity<NeuCharChatTrajectory>()
            .HasIndex(item => new { item.SessionId, item.UserId, item.AddTime });
        modelBuilder.Entity<NeuCharChatTrajectoryEvent>()
            .HasIndex(item => new { item.TrajectoryId, item.Sequence })
            .IsUnique();

        var providerName = Database.ProviderName ?? string.Empty;
        var largeTextType = providerName.Contains("Oracle", StringComparison.OrdinalIgnoreCase)
            ? "NCLOB"
            : providerName.Contains("Dm", StringComparison.OrdinalIgnoreCase)
                ? "NVARCHAR2(32767)"
                : providerName.Contains("MySql", StringComparison.OrdinalIgnoreCase)
                    ? "longtext"
                    : providerName.Contains("SqlServer", StringComparison.OrdinalIgnoreCase)
                        ? "nvarchar(max)"
                        : "TEXT";

        SetLargeText<NeuCharChatTrajectory>(modelBuilder, largeTextType,
            nameof(NeuCharChatTrajectory.SessionStateJson), nameof(NeuCharChatTrajectory.LastError));
        SetLargeText<NeuCharChatSessionModule>(modelBuilder, largeTextType,
            nameof(NeuCharChatSessionModule.SelectedFunctionKeysJson));
        SetLargeText<NeuCharChatSession>(modelBuilder, largeTextType,
            nameof(NeuCharChatSession.ConnectorInstanceIdsJson));
        SetLargeText<NeuCharChatTrajectoryEvent>(modelBuilder, largeTextType,
            nameof(NeuCharChatTrajectoryEvent.Content), nameof(NeuCharChatTrajectoryEvent.PayloadJson));
    }

    private static void SetLargeText<TEntity>(
        ModelBuilder modelBuilder,
        string columnType,
        params string[] propertyNames)
        where TEntity : class
    {
        var entity = modelBuilder.Entity<TEntity>();
        foreach (var propertyName in propertyNames)
        {
            entity.Property<string>(propertyName).HasColumnType(columnType);
        }
    }
}
