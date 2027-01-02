/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: XncfDevelopmentJobRequest.cs
    File description: Related implementation.

    Created by: Senparc - 20260814

    Modified by: Senparc - 20260815
    Change description: v0.41.0 Updated module behavior and related support.

    Modified by: Senparc - 20260822
    Change description: v0.41.0 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.41.10 Localized XNCF Builder tools and template surfaces

    Modified by: Senparc - 20270102
    Change description: v1.0.4-preview.5 Align the module-reported version with the package version.

----------------------------------------------------------------*/

using System;
using Senparc.Ncf.XncfBase.FunctionRenders;
using Senparc.Xncf.XncfBuilder.Domain.Services.Development;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.XncfBase;
using Senparc.Ncf.XncfBase.Functions;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace Senparc.Xncf.XncfBuilder.OHS.PL
{
    public sealed class XncfDevelopmentStartRequest : FunctionAppRequestBase
    {
        [Required, MaxLength(1200)]
        public string SlnFilePath { get; set; }

        [Required]
        public XncfDevelopmentJobMode Mode { get; set; }

        /// <summary>Create mode: complete name is derived from OrgName + XncfName.</summary>
        [MaxLength(256)]
        public string ModuleProjectName { get; set; }

        [MaxLength(100)]
        public string OrgName { get; set; }

        [MaxLength(100)]
        public string XncfName { get; set; }

        [MaxLength(50)]
        public string TargetFramework { get; set; } = "net10.0";

        [MaxLength(50)]
        public string Version { get; set; } = "0.1.0";

        [MaxLength(100)]
        public string MenuName { get; set; }

        [MaxLength(100)]
        public string Icon { get; set; } = "fa fa-puzzle-piece";

        [MaxLength(400)]
        public string Description { get; set; }

        [Required, MaxLength(4000)]
        public string Requirement { get; set; }

        public bool IncludeFunction { get; set; }
        public bool IncludeDatabase { get; set; }
        public bool IncludeWeb { get; set; }
        public bool IncludeWebApi { get; set; }
        public bool IncludeSample { get; set; }
    }

    public class XncfDevelopmentJobIdRequest : FunctionAppRequestBase
    {
        [Required, MaxLength(64)]
        public string JobId { get; set; }
    }

    public class XncfDevelopmentReadFileRequest : XncfDevelopmentJobIdRequest
    {
        [Required, MaxLength(500)]
        public string RelativeFilePath { get; set; }
    }

    public sealed class XncfDevelopmentWriteFileRequest : XncfDevelopmentReadFileRequest
    {
        [Required, MaxLength(4 * 1024 * 1024)]
        public string Content { get; set; }

        [MaxLength(64)]
        public string ExpectedSha256 { get; set; }
    }

    public sealed class XncfDevelopmentMigrationsRequest : XncfDevelopmentJobIdRequest
    {
        [Required, MaxLength(100)]
        [LocalizedDescription(typeof(XncfBuilderResource), "Parameter.XncfBuilder.Development.Migrations.MigrationName")]
        public string MigrationName { get; set; }

        [Required]
        [LocalizedDescription(typeof(XncfBuilderResource), "Parameter.XncfBuilder.Development.Migrations.DatabaseProviders")]
        [FunctionParameterUi(ParameterType.CheckBoxList, nameof(DatabaseProviderOptions))]
        public string[] DatabaseProviders { get; set; } = Array.Empty<string>();

        [System.Text.Json.Serialization.JsonIgnore]
        public SelectionList DatabaseProviderOptions { get; set; } = new(
            SelectionType.CheckBoxList,
            new[]
            {
                new SelectionItem(MultipleDatabaseType.Sqlite.ToString(), "SQLite", "", false),
                new SelectionItem(MultipleDatabaseType.SqlServer.ToString(), "SQL Server", "", false),
                new SelectionItem(MultipleDatabaseType.MySql.ToString(), "MySQL", "", false),
                new SelectionItem(MultipleDatabaseType.PostgreSQL.ToString(), "PostgreSQL", "", false),
                new SelectionItem(MultipleDatabaseType.Oracle.ToString(), "Oracle", "", false),
                new SelectionItem(MultipleDatabaseType.Dm.ToString(), "DM", "", false)
            });

        public override Task LoadData(IServiceProvider serviceProvider)
        {
            var currentProvider = DatabaseConfigurationFactory.Instance.Current.MultipleDatabaseType.ToString();
            DatabaseProviders = new[] { currentProvider };
            DatabaseProviderOptions.SelectedValues = DatabaseProviders;
            foreach (var item in DatabaseProviderOptions.Items)
            {
                item.DefaultSelected = string.Equals(item.Value, currentProvider, StringComparison.OrdinalIgnoreCase);
            }
            return Task.CompletedTask;
        }
    }

    public sealed class XncfDevelopmentGitCommitRequest : XncfDevelopmentJobIdRequest
    {
        [Required, MaxLength(200)]
        [LocalizedDescription(typeof(XncfBuilderResource), "Parameter.XncfBuilder.Development.Git.CommitMessage")]
        public string Message { get; set; }
    }
}
