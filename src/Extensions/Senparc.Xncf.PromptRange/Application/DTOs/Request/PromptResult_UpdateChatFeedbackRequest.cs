/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: PromptResult_UpdateChatFeedbackRequest.cs
    File description: PromptResult_UpdateChatFeedbackRequest related implementation

    Created by: Senparc - 20260704

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.20.16 Localized PromptRange administration and runtime surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.17.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System.ComponentModel.DataAnnotations;

namespace Senparc.Xncf.PromptRange.OHS.Local.PL.Request
{
    /// <summary>Requests an update to user feedback for a prompt-result chat.</summary>
    public class PromptResult_UpdateChatFeedbackRequest
    {
        /// <summary>Gets or sets the chat message identifier.</summary>
        [Required]
        public int ChatId { get; set; }

        /// <summary>Gets or sets the optional positive/negative feedback value.</summary>
        public bool? Feedback { get; set; }
    }
}
