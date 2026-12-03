/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AIKernelSenparcEntities.cs
    File description: AIKernelSenparcEntities related implementation

    Created by: Senparc - 20231220

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20260915
    Change description: v0.16.0 Updated module behavior and related support.

    Modified by: Senparc - 20261009
    Change description: v0.16.4 Updated module behavior and related support.

    Modified by: Senparc - 20261021
    Change description: v0.17.0 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.17.0 add AITokenUsageRecorder and related services for token usage tracking

    Modified by: Senparc - 20261119
    Change description: v0.17.4 Localized AI fine-tuning and monitoring surfaces

    Modified by: Senparc - 20261127
    Change description: v0.17.4.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 fix: revert Senparc.AI version to 0.27.4 and enhance JSON action extraction

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.Database;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.XncfBase.Database;

namespace Senparc.Xncf.AIKernel.Models
{
    public class AIKernelSenparcEntities : XncfDatabaseDbContext
    {
        /// <summary>
        /// Initializes the AIKernel database context.
        /// </summary>
        /// <param name="dbContextOptions">The EF Core context options.</param>
        public AIKernelSenparcEntities(DbContextOptions dbContextOptions) : base(dbContextOptions)
        {
        }

        public DbSet<AIModel> AiModels { get; set; }
        public DbSet<AIVector> AiVectors { get; set; }
        public DbSet<AITokenUsage> AiTokenUsages { get; set; }
        public DbSet<AIFineTuningWorker> AiFineTuningWorkers { get; set; }
        public DbSet<AIFineTuningDataset> AiFineTuningDatasets { get; set; }
        public DbSet<AIFineTuningJob> AiFineTuningJobs { get; set; }
        public DbSet<AIFineTuningEvent> AiFineTuningEvents { get; set; }
        public DbSet<AIFineTuningArtifact> AiFineTuningArtifacts { get; set; }
        public DbSet<AIFineTuningMigration> AiFineTuningMigrations { get; set; }
        public DbSet<AIFineTuningDatasetProposal> AiFineTuningDatasetProposals { get; set; }
        public DbSet<AIFineTuningModelProposal> AiFineTuningModelProposals { get; set; }
        public DbSet<AIFineTuningCanaryRun> AiFineTuningCanaryRuns { get; set; }
        public DbSet<AIFineTuningRuntimeDeployment> AiFineTuningRuntimeDeployments { get; set; }

        //DOT REMOVE OR MODIFY THIS LINE - Entities Point
        //ex. public DbSet<Color> Colors { get; set; }


        // Keep provider-specific model configuration in the generated migrations.
    }
}
