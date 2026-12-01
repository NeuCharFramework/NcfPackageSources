/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: XncfDevelopmentJob.cs
    File description: Related implementation.

    Created by: Senparc - 20260814

    Modified by: Senparc - 20260815
    Change description: v0.41.0 Updated module behavior and related support.

    Modified by: Senparc - 20260822
    Change description: v0.41.0 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.41.7 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.41.10 Localized XNCF Builder tools and template surfaces

    Modified by: Senparc - 20261127
    Change description: v0.42.0.0 add MCP endpoint gateway and tool invocation contracts

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Applied standardized copyright headers, XML documentation, and localization metadata across touch...

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using Senparc.Xncf.XncfBuilder.Domain.Services.Development;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.XncfBuilder
{
    [Table(Register.DATABASE_PREFIX + nameof(XncfDevelopmentJob))]
    [Serializable]
    //Legacy comment translated to English.
    public class XncfDevelopmentJob : EntityBase<int>
    {
        [Required, MaxLength(64)]
        public string JobId { get; private set; }

        [Required, MaxLength(64)]
        public string ChangeSetId { get; private set; }

        /// <summary>Admin user that initiated the sandbox workload and receives its quota.</summary>
        public int OwnerAdminUserId { get; private set; }

        [Required]
        public XncfDevelopmentJobMode Mode { get; private set; }

        [Required, MaxLength(256)]
        public string ModuleProjectName { get; private set; }

        [Required, MaxLength(1200)]
        public string TargetSolutionFilePath { get; private set; }

        [MaxLength(1200)]
        public string WorkspaceRootPath { get; private set; }

        [MaxLength(1200)]
        public string WorkspaceSolutionFilePath { get; private set; }

        [MaxLength(4000)]
        public string Requirement { get; private set; }

        [Required]
        public XncfDevelopmentJobStage Stage { get; private set; }

        [MaxLength(1000)]
        public string StatusMessage { get; private set; }

        public string ErrorMessage { get; private set; }

        [MaxLength(64)]
        public string TargetModuleFingerprint { get; private set; }

        [MaxLength(64)]
        public string WorkspaceModuleFingerprint { get; private set; }

        public string ValidationSummary { get; private set; }

        public string DiffSummary { get; private set; }

        [MaxLength(4000)]
        public string DiffArtifactJson { get; private set; }

        [MaxLength(4000)]
        public string ReviewArtifactJson { get; private set; }

        [MaxLength(128)]
        public string PreviewSessionId { get; private set; }

        [MaxLength(64)]
        public string SandboxSessionId { get; private set; }

        [MaxLength(500)]
        public string PreviewUrl { get; private set; }

        [Required]
        public DateTime CreatedAtUtc { get; private set; }

        [Required]
        public DateTime UpdatedAtUtc { get; private set; }

        public DateTime? CompletedAtUtc { get; private set; }

        public DateTime? MergeRequestedAtUtc { get; private set; }

        public DateTime? AppliedAtUtc { get; private set; }

        /// <summary>
        /// Initializes an empty development-job entity for ORM materialization.
        /// </summary>
        private XncfDevelopmentJob()
        {
        }

        /// <summary>
        /// Initializes a development-job entity from a persistence snapshot.
        /// </summary>
        /// <param name="snapshot">The source snapshot.</param>
        internal XncfDevelopmentJob(XncfDevelopmentJobSnapshot snapshot)
        {
            JobId = snapshot.JobId;
            Apply(snapshot);
        }

        /// <summary>
        /// Applies snapshot state to the persisted development-job entity.
        /// </summary>
        /// <param name="snapshot">The source snapshot.</param>
        internal void Apply(XncfDevelopmentJobSnapshot snapshot)
        {
            Mode = snapshot.Mode;
            ChangeSetId = snapshot.ChangeSetId;
            OwnerAdminUserId = snapshot.OwnerAdminUserId;
            ModuleProjectName = snapshot.ModuleProjectName;
            TargetSolutionFilePath = snapshot.TargetSolutionFilePath;
            WorkspaceRootPath = snapshot.WorkspaceRootPath;
            WorkspaceSolutionFilePath = snapshot.WorkspaceSolutionFilePath;
            Requirement = snapshot.Requirement;
            Stage = snapshot.Stage;
            StatusMessage = snapshot.StatusMessage;
            ErrorMessage = snapshot.ErrorMessage;
            TargetModuleFingerprint = snapshot.TargetModuleFingerprint;
            WorkspaceModuleFingerprint = snapshot.WorkspaceModuleFingerprint;
            ValidationSummary = snapshot.ValidationSummary;
            DiffSummary = snapshot.DiffSummary;
            DiffArtifactJson = snapshot.DiffArtifactJson;
            ReviewArtifactJson = snapshot.ReviewArtifactJson;
            PreviewSessionId = snapshot.PreviewSessionId;
            SandboxSessionId = snapshot.SandboxSessionId;
            PreviewUrl = snapshot.PreviewUrl;
            CreatedAtUtc = snapshot.CreatedAt.UtcDateTime;
            UpdatedAtUtc = snapshot.UpdatedAt.UtcDateTime;
            CompletedAtUtc = snapshot.CompletedAt?.UtcDateTime;
            MergeRequestedAtUtc = snapshot.MergeRequestedAt?.UtcDateTime;
            AppliedAtUtc = snapshot.AppliedAt?.UtcDateTime;
        }
    }
}
