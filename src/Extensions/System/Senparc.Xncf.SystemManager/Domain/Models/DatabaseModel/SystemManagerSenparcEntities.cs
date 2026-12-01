/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: SystemManagerSenparcEntities.cs
    File description: SystemManagerSenparcEntities related implementation

    Created by: Senparc - 20211128

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.15.14 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.15.14.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.Database;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.XncfBase.Database;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.SystemManager.Domain.DatabaseModel
{
    /// <summary>
    /// EF Core context for SystemManager configuration and feedback entities.
    /// </summary>
    public class SystemManagerSenparcEntities : XncfDatabaseDbContext
    {
        public SystemManagerSenparcEntities(DbContextOptions dbContextOptions) : base(dbContextOptions)
        {
        }

        /// <summary>Gets or sets persisted system configuration records.</summary>
        public DbSet<SystemConfig> SystemConfigs { get; set; }

        /// <summary>Gets or sets persisted feedback records.</summary>
        public DbSet<FeedBack> FeedBacks { get; set; }

        /// <summary>Gets or sets persistent Looping Engineering ChangeSets.</summary>
        public DbSet<LoopingChangeSet> LoopingChangeSets { get; set; }

        /// <summary>Gets or sets bounded validation evidence for Looping ChangeSets.</summary>
        public DbSet<LoopingChangeSetEvidence> LoopingChangeSetEvidence { get; set; }

        /// <summary>Gets bounded runtime/user feedback signals for Loop proposals.</summary>
        public DbSet<LoopFeedback> LoopFeedbacks { get; set; }

        //DOT REMOVE OR MODIFY THIS LINE - Entities Point
        //ex. public DbSet<Color> Colors { get; set; }

        //Legacy comment translated to English.
        //protected override void OnModelCreating(ModelBuilder modelBuilder)
        //{
        //}
    }
}
