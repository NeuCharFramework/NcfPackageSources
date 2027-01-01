/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: McpInboundGateway.cs
    File description: persisted enablement and token hash for the inbound NCF MCP address

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.1-preview.6 Align the module-reported version with the package version.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.MCP.Models.DatabaseModel;

/// <summary>
/// Stores the single inbound MCP gateway switch. The address stays closed
/// until an administrator enables it and issues a bearer token.
/// </summary>
[Table(Register.DATABASE_PREFIX + nameof(McpInboundGateway))]
[Serializable]
public class McpInboundGateway : EntityBase<int>
{
    public bool Enabled { get; set; }

    public int AdminUserId { get; set; }

    [MaxLength(128)]
    public string? TokenHash { get; set; }

    [MaxLength(16)]
    public string? TokenHint { get; set; }
}
