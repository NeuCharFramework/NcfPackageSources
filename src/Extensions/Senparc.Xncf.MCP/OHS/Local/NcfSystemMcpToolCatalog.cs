/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: NcfSystemMcpToolCatalog.cs
    File description: inbound MCP tools exposed only on /mcp-ncf

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.1-preview.6 Align the module-reported version with the package version.

----------------------------------------------------------------*/

using ModelContextProtocol.Server;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace Senparc.Xncf.MCP.OHS.Local;

internal static class NcfSystemMcpToolCatalog
{
    public static IReadOnlyList<McpServerTool> CreateTools()
    {
        return new[]
        {
            Create(nameof(NcfSystemMcpTools.Chat)),
            Create(nameof(NcfSystemMcpTools.Approve)),
            Create(nameof(NcfSystemMcpTools.ListSessions)),
            Create(nameof(NcfSystemMcpTools.ListWorkflows))
        };
    }

    private static McpServerTool Create(string methodName)
    {
        var method = typeof(NcfSystemMcpTools).GetMethod(methodName, BindingFlags.Public | BindingFlags.Static)
            ?? throw new MissingMethodException(typeof(NcfSystemMcpTools).FullName, methodName);
        return McpServerTool.Create(method, target: null);
    }
}
