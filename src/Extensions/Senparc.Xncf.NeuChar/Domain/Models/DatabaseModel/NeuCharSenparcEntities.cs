/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharSenparcEntities.cs
    File description: Senparc.Xncf.NeuChar.Domain.Models.DatabaseModel related implementation

    Created by: Senparc - 20261128

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 enhance workspace runtime capabilities in NeuChar

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.XncfBase.Database;
using System;

namespace Senparc.Xncf.NeuChar.Domain.Models.DatabaseModel;

public class NeuCharSenparcEntities : XncfDatabaseDbContext
{
    public NeuCharSenparcEntities(DbContextOptions dbContextOptions) : base(dbContextOptions)
    {
    }

    public DbSet<NeuCharSession> NeuCharSessions { get; set; }
    public DbSet<NeuCharMemoryState> NeuCharMemoryStates { get; set; }
    public DbSet<NeuCharMessage> NeuCharMessages { get; set; }
    public DbSet<NeuCharSessionModule> NeuCharSessionModules { get; set; }
    public DbSet<NeuCharSessionWorkflow> NeuCharSessionWorkflows { get; set; }
    public DbSet<NeuCharTrajectory> NeuCharTrajectories { get; set; }
    public DbSet<NeuCharTrajectoryEvent> NeuCharTrajectoryEvents { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<NeuCharSessionWorkflow>()
            .HasIndex(item => new { item.SessionId, item.WorkflowId })
            .IsUnique();
        modelBuilder.Entity<NeuCharTrajectory>()
            .HasIndex(item => new { item.SessionId, item.UserId, item.AddTime });
        modelBuilder.Entity<NeuCharTrajectoryEvent>()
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

        SetLargeText<NeuCharTrajectory>(modelBuilder, largeTextType,
            nameof(NeuCharTrajectory.SessionStateJson), nameof(NeuCharTrajectory.LastError));
        SetLargeText<NeuCharTrajectoryEvent>(modelBuilder, largeTextType,
            nameof(NeuCharTrajectoryEvent.Content), nameof(NeuCharTrajectoryEvent.PayloadJson));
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
