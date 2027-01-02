/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: MCPSenparcEntities.cs
    File description: MCPSenparcEntities related implementation

    Created by: Senparc - 20250325

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261103
    Change description: v0.5.10 Remove DatabaseSample and related components from MCP extension

    Modified by: Senparc - 20261119
    Change description: v0.5.14 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20270102
    Change description: v1.1.1-preview.6 Align the module-reported version with the package version.

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Database;
using Senparc.Ncf.XncfBase.Database;
using Senparc.Xncf.MCP.Models.DatabaseModel;
using System;

namespace Senparc.Xncf.MCP.Models
{
    public class MCPSenparcEntities : XncfDatabaseDbContext
    {
        public MCPSenparcEntities(DbContextOptions dbContextOptions) : base(dbContextOptions)
        {
        }

        public DbSet<MCPEndpoint> MCPEndpoints { get; set; }

        public DbSet<McpInboundGateway> McpInboundGateways { get; set; }

        //DOT REMOVE OR MODIFY THIS LINE - Entities Point

        /// <summary>
        /// Keeps Oracle tool-catalog JSON on CLOB so endpoint tests are not truncated.
        /// </summary>
        /// <param name="modelBuilder">The Entity Framework Core model builder.</param>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            if (Database.ProviderName?.IndexOf("Oracle", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                modelBuilder.Entity<MCPEndpoint>()
                    .Property(entity => entity.LastToolsJson)
                    .HasColumnType("CLOB");
            }
        }
    }
}
