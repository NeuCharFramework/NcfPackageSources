/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: SenparcDbContextFactoryConfig.cs
    File description: Data models, DTOs, and mapping definitions

    Created by: Senparc - 20260810

    Modified by: Senparc - 20260813
    Change description: v0.1.0-preview1 improve workflow orchestration, replay, Webhook, and parallel execution

    Modified by: Senparc - 20261119
    Change description: v0.4.7 Localized Workflow designer and runtime surfaces

    Modified by: Senparc - 20261127
    Change description: v0.5.0.0 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 fix: revert Senparc.AI version to 0.27.4 and enhance JSON action extraction

----------------------------------------------------------------*/

using System;
using System.IO;

namespace Senparc.Xncf.NeuCharWorkflow.Models;

/// <summary>Design-time migration factory that locates the host configuration path.</summary>
public static class SenparcDbContextFactoryConfig
{
    private static string? _rootDirectoryPath;

    public static string RootDirectoryPath => _rootDirectoryPath ??= ResolveRootDirectoryPath();

    /// <summary>
    /// Searches the application base and current directory ancestry for the host web root.
    /// </summary>
    /// <returns>The discovered host directory, or the current directory as fallback.</returns>
    private static string ResolveRootDirectoryPath()
    {
        foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
            {
                var simulatedSite = Path.Combine(directory.FullName, "tools", "NcfWebAdminBaseline", "Senparc.Web");
                if (Directory.Exists(simulatedSite))
                {
                    return simulatedSite;
                }
                var siblingWeb = Path.Combine(directory.FullName, "Senparc.Web");
                if (Directory.Exists(siblingWeb))
                {
                    return siblingWeb;
                }
            }
        }
        return Directory.GetCurrentDirectory();
    }
}
