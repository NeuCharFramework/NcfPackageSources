/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AIVector.cs
    File description: AIVector related implementation

    Created by: Senparc - 20250402

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.17.4 Localized AI fine-tuning and monitoring surfaces

    Modified by: Senparc - 20261127
    Change description: v0.17.4.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 fix: revert Senparc.AI version to 0.27.4 and enhance JSON action extraction

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;
using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Senparc.AI;
using Senparc.Xncf.AIKernel.OHS.Local.PL;
using Senparc.Xncf.AIKernel.Domain.Models;
using Senparc.AI.Interfaces;

namespace Senparc.Xncf.AIKernel.Models
{
    /// <summary>
    /// Stores one vector-database provider configuration.
    /// </summary>
    [Table(Register.DATABASE_PREFIX + nameof(AIVector))] //a prefix is required to prevent system-wide conflicts
    [Serializable]
    public class AIVector : EntityBase<int>
    {
        /// <summary>
        /// Gets the stable application alias used to select this vector configuration.
        /// </summary>
        [Required, MaxLength(50)]
        public string Alias { get; private set; }


        /// <summary>
        /// Gets the provider-specific vector database identifier.
        /// </summary>
        [Required, MaxLength(100)]
        public string VectorId { get; private set; }

        /// <summary>
        /// Gets the administrator-facing vector configuration name.
        /// </summary>
        [MaxLength(150)]
        public string Name { get; private set; }

        /// <summary>
        /// Gets the connection string or provider configuration used by the vector store.
        /// </summary>
        public string ConnectionString { get; private set; }

        /// <summary>
        /// Gets the vector database provider type.
        /// </summary>
        [Required]
        public VectorDBType VectorDBType { get; private set; }

        /// <summary>
        /// Gets the optional administrative note.
        /// </summary>
        public string Note { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the configuration is shared.
        /// </summary>
        [Required, DefaultValue(false)]
        public bool IsShared { get; private set; } = false;


        /// <summary>
        /// Gets a value indicating whether the configuration is shown in selection APIs.
        /// </summary>
        [Required, DefaultValue(true)]
        public bool Show { get; private set; }


        /// <summary>
        /// Initializes a visible vector database configuration.
        /// </summary>
        /// <param name="name">The display name.</param>
        /// <param name="connectionString">The provider connection string.</param>
        /// <param name="vectorDBType">The vector database provider type.</param>
        /// <param name="note">Optional administrative note.</param>
        /// <param name="alias">The stable alias.</param>
        /// <param name="vectorId">The provider-specific vector identifier.</param>
        public AIVector(string name, string connectionString, VectorDBType vectorDBType, string note, string alias, string vectorId)
        {
            Name = name;
            ConnectionString = connectionString;
            VectorDBType = vectorDBType;
            Note = note;
            Alias = alias;
            VectorId = vectorId;
            Show = true;
            IsShared = false;
        }

        /// <summary>
        /// Initializes a vector configuration from an application request.
        /// </summary>
        /// <param name="orEditRequest">The vector configuration request.</param>
        public AIVector(AIVector_CreateOrEditRequest orEditRequest) : this(orEditRequest.Name, orEditRequest.ConnectionString,orEditRequest.VectorDBType, orEditRequest.Note, orEditRequest.Alias, orEditRequest.VectorId)
        {
        }

        /// <summary>
        /// Changes whether this vector configuration is visible to selection APIs.
        /// </summary>
        /// <param name="show">Whether the configuration should be visible.</param>
        /// <returns>This vector entity.</returns>
        public AIVector SwitchShow(bool show)
        {
            Show = show;
            return this;
        }

        /// <summary>
        /// Replaces editable vector configuration fields from an application request.
        /// </summary>
        /// <param name="request">The replacement vector configuration.</param>
        /// <returns>This updated vector entity.</returns>
        public AIVector Update(AIVector_CreateOrEditRequest request)
        {
            VectorId = request.VectorId;
            Name = request.Name;
            // Keep the stored secret when an edit response intentionally omits it.
            if (!string.IsNullOrWhiteSpace(request.ConnectionString))
            {
                ConnectionString = request.ConnectionString;
            }
            VectorDBType = request.VectorDBType;
            Note = request.Note;
            Alias = request.Alias;
            VectorId = request.VectorId;
            IsShared = request.IsShared;
            SwitchShow(request.Show);
            return this;
        }
    }
}
