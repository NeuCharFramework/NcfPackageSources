/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharMemoryRequests.cs
    File description: NeuCharMemoryRequests related definitions and implementation

    Created by: Senparc - 20261103

    Modified by: Senparc - 20261103
    Change description: v0.12.15 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 enhance workspace runtime capabilities in NeuChar

----------------------------------------------------------------*/

using System.ComponentModel.DataAnnotations;
using Senparc.Xncf.NeuChar.Domain.Services;

namespace Senparc.Xncf.NeuChar.OHS.Local.AppService;

public sealed class SaveNeuCharMemoryRequest
{
    public int SessionId { get; set; }
    [Required(AllowEmptyStrings = true), MaxLength(32)]
    public string Revision { get; set; }
    [Required(AllowEmptyStrings = true), MaxLength(32000)]
    public string Markdown { get; set; }
    [Required(AllowEmptyStrings = true), MaxLength(2000)]
    public string SystemMessage { get; set; }
}

public sealed class SetNeuCharMemoryRequest
{
    public int SessionId { get; set; }
    [Required(AllowEmptyStrings = true), MaxLength(32)]
    public string Revision { get; set; }
    public bool Enabled { get; set; }
    public NeuCharMemoryMode? Mode { get; set; }
}

public sealed class EditNeuCharMemoryRequest
{
    public int SessionId { get; set; }
    [Required(AllowEmptyStrings = true), MaxLength(32)]
    public string Revision { get; set; }
    public NeuCharMemoryEdit Entry { get; set; }
}

public sealed record NeuCharSystemMessageView(string Revision, string SystemMessage);
