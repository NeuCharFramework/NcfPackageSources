/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatMemoryRequests.cs
    File description: NeuCharChatMemoryRequests related definitions and implementation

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

using System.ComponentModel.DataAnnotations;
using Senparc.Xncf.NeuCharChat.Domain.Services;

namespace Senparc.Xncf.NeuCharChat.OHS.Local.AppService;

public sealed class SaveNeuCharChatMemoryRequest
{
    public int SessionId { get; set; }
    [Required(AllowEmptyStrings = true), MaxLength(32)]
    public string Revision { get; set; }
    [Required(AllowEmptyStrings = true), MaxLength(32000)]
    public string Markdown { get; set; }
    [Required(AllowEmptyStrings = true), MaxLength(2000)]
    public string SystemMessage { get; set; }
}

public sealed class SetNeuCharChatMemoryRequest
{
    public int SessionId { get; set; }
    [Required(AllowEmptyStrings = true), MaxLength(32)]
    public string Revision { get; set; }
    public bool Enabled { get; set; }
    public NeuCharChatMemoryMode? Mode { get; set; }
}

public sealed class EditNeuCharChatMemoryRequest
{
    public int SessionId { get; set; }
    [Required(AllowEmptyStrings = true), MaxLength(32)]
    public string Revision { get; set; }
    public NeuCharChatMemoryEdit Entry { get; set; }
}

public sealed record NeuCharChatSystemMessageView(string Revision, string SystemMessage);
