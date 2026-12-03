/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatMemoryState.cs
    File description: NeuCharChatMemoryState related definitions and implementation

    Created by: Senparc - 20261103

    Modified by: Senparc - 20261103
    Change description: v0.12.15 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.Core.Models;

namespace Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;

[Table(Register.DATABASE_PREFIX + nameof(NeuCharChatMemoryState))]
[Index(nameof(TenantId), nameof(UserId), IsUnique = true)]
public class NeuCharChatMemoryState : EntityBase<int>
{
    public int UserId { get; set; }
    [Required, MaxLength(32), ConcurrencyCheck]
    public string Revision { get; set; } = "";
    [Required]
    public byte[] Payload { get; set; } = Array.Empty<byte>();
}
