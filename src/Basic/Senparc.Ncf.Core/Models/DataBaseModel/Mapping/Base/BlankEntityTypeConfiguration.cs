/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: BlankEntityTypeConfiguration.cs
    File description: BlankEntityTypeConfiguration related implementation

    Created by: Senparc - 20200724

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.31.1-preview12 Improved core module metadata, localization support, and source comments

    Modified by: Senparc - 20261127
    Change description: v0.31.1.2-preview13 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Senparc.Ncf.Core.Models.DataBaseModel
{
    /// <summary>
    /// Provides an intentionally empty EF Core configuration for an entity type.
    /// </summary>
    /// <typeparam name="TEntity">The entity type being configured.</typeparam>
    public class BlankEntityTypeConfiguration<TEntity> : IEntityTypeConfiguration<TEntity>
         where TEntity : class
    {
        /// <inheritdoc />
        public void Configure(EntityTypeBuilder<TEntity> builder)
        {
            
        }
    }
}
