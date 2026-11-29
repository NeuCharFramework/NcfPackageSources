/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharMemoryState.cs
    File description: NeuCharMemoryState related definitions and implementation

    Created by: Senparc - 20261103

    Modified by: Senparc - 20261103
    Change description: v0.12.15 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 enhance workspace runtime capabilities in NeuChar

----------------------------------------------------------------*/

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.Core.Models;

namespace Senparc.Xncf.NeuChar.Domain.Models.DatabaseModel;

[Table(Register.DATABASE_PREFIX + nameof(NeuCharMemoryState))]
[Index(nameof(TenantId), nameof(UserId), IsUnique = true)]
public class NeuCharMemoryState : EntityBase<int>
{
    public int UserId { get; set; }
    [Required, MaxLength(32), ConcurrencyCheck]
    public string Revision { get; set; } = "";
    [Required]
    public byte[] Payload { get; set; } = Array.Empty<byte>();
}
