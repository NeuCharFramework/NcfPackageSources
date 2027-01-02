/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: XncfDevelopmentPromptBuilder.cs
    File description: Senparc.Xncf.XncfBuilder.Domain.Services.Development related implementation

    Created by: Senparc - 20270101

    Modified by: Senparc - 20270102
    Change description: v1.0.4-preview.5 Align the module-reported version with the package version.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using Senparc.Ncf.XncfBase;

namespace Senparc.Xncf.XncfBuilder.Domain.Services.Development;

/// <summary>
/// Builds task-specific XNCF implementation guidance from the running NCF installation.
/// The instructions guide generation; the workspace and Sandbox restrictions remain the
/// enforcement boundary.
/// </summary>
public static class XncfDevelopmentPromptBuilder
{
    public static string Build(string moduleProjectName, string databaseProvider)
    {
        if (string.IsNullOrWhiteSpace(moduleProjectName))
        {
            throw new ArgumentException("XNCF module name is required.", nameof(moduleProjectName));
        }

        if (string.IsNullOrWhiteSpace(databaseProvider))
        {
            throw new ArgumentException("The active database provider is required.", nameof(databaseProvider));
        }

        var abstractions = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetName().Name)
            .Where(name => !string.IsNullOrWhiteSpace(name)
                && name.StartsWith("Senparc.Xncf.", StringComparison.Ordinal)
                && name.EndsWith(".Abstractions", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        var abstractionList = abstractions.Length == 0
            ? "No separately loaded XNCF Abstractions assemblies were discovered. Do not reference implementation assemblies from other modules."
            : string.Join(Environment.NewLine, abstractions.Select(name => $"- {name}"));

        return $"""
            XNCF implementation contract for {moduleProjectName}

            The active production database provider is {databaseProvider}. At minimum, generate and validate migrations for this provider. Keep the module's provider-specific context and migration namespaces consistent with the installed NCF template. Migration source files must be created only by the approved `dotnet ef migrations add` workflow; never write or hand-edit migration files.

            Follow the repository's XNCF conventions: inherit the standard EntityBase/ServiceBase/RepositoryBase types where applicable; keep API boundaries in AppService/DTOs; use AutoMapper for entity/DTO mapping; keep table names prefixed through Register.DATABASE_PREFIX; localize user-visible text with the module's .resx resources; and apply the existing administrator/role permission patterns to every page and operation.

            Use only cross-module contracts from these installed Abstractions assemblies when a dependency is needed. Do not reference another module's implementation project or concrete services directly:
            {abstractionList}

            Limit edits to {moduleProjectName}. Do not add package sources, arbitrary PackageReferences, MSBuild targets, secrets, or host-wide configuration. Keep the module buildable against the current NCF target framework and installed dependency versions. The prompt is guidance only: workspace allowlists, Sandbox validation, and separate administrator approval still apply.
            """;
    }
}
