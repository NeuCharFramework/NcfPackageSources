/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatMessageDto.cs
    File description: Related implementation.

    Created by: Senparc - 20260325

    Modified by: Senparc - 20260915
    Change description: v0.8.0 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.12.15 add comprehensive unit tests for NeuCharChatWorkspaceAssetService functionality

    Modified by: Senparc - 20261105
    Change description: v0.12.26 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261127
    Change description: v0.12.30 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/
using Senparc.Xncf.NeuCharChat.Domain.Services;
using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using Senparc.Xncf.PromptRange.Abstractions.References;

namespace Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel.Dto
{
    /// <summary>
    /// Represents an administrator chat message projected for transport to the client.
    /// The DTO includes conversation ordering, model provenance, attachments, references,
    /// and optional trajectory metadata.
    /// </summary>
    public class NeuCharChatMessageDto : DtoBase<int>
    {
        /// <summary>
        /// Gets or sets the identifier of the conversation session containing this message.
        /// </summary>
        public int SessionId { get; set; }

        /// <summary>
        /// Gets or sets the role that produced the message.
        /// </summary>
        public ChatMessageRoleType RoleType { get; set; }

        /// <summary>
        /// Gets or sets the message text.
        /// </summary>
        public string Content { get; set; }
        public IReadOnlyList<NeuCharChatAttachment> Attachments { get; set; } = Array.Empty<NeuCharChatAttachment>();
        public IReadOnlyList<PromptReference> PromptReferences { get; set; } = Array.Empty<PromptReference>();

        /// <summary>
        /// Gets or sets the sequence number used to order this message within its session.
        /// </summary>
        public int Sequence { get; set; }

        /// <summary>
        /// Gets or sets the feedback state supplied by the administrator.
        /// </summary>
        public MessageFeedbackType UserFeedback { get; set; }

        /// <summary>
        /// Gets or sets the model identifier that generated this message, when available.
        /// </summary>
        public string ModelIdentifier { get; set; }

        public int? TrajectoryId { get; set; }

        public int? TrajectorySequence { get; set; }

        /// <summary>
        /// Creates a transport DTO from a persisted <see cref="NeuCharChatMessage"/> entity.
        /// Attachment and prompt-reference payloads are expanded through the entity helpers.
        /// </summary>
        /// <param name="entity">The persisted message; <see langword="null"/> returns <see langword="null"/>.</param>
        /// <returns>A populated message DTO, or <see langword="null"/> when <paramref name="entity"/> is null.</returns>
        public static NeuCharChatMessageDto CreateFromEntity(NeuCharChatMessage entity)
        {
            if (entity == null) return null;

            return new NeuCharChatMessageDto
            {

                Id = entity.Id,
                AddTime = entity.AddTime,
                LastUpdateTime = entity.LastUpdateTime,
                TenantId = entity.TenantId,
                Flag = entity.Flag,


                SessionId = entity.SessionId,
                RoleType = entity.RoleType,
                Content = entity.Content,
                Attachments = entity.GetAttachments(),
                PromptReferences = entity.GetPromptReferences(),
                Sequence = entity.Sequence,
                UserFeedback = entity.UserFeedback,
                ModelIdentifier = entity.ModelIdentifier,
                TrajectoryId = entity.TrajectoryId,
                TrajectorySequence = entity.TrajectorySequence
            };
        }
    }

    /// <summary>
    /// Carries the user input required to append a message to an administrator chat session.
    /// </summary>
    public class ChatMessageInputDto
    {
        /// <summary>
        /// Gets or sets the target chat session identifier.
        /// </summary>
        [Required]
        public int SessionId { get; set; }

        /// <summary>
        /// Gets or sets the optional AI model identifier requested for the message.
        /// </summary>
        public int AiModelId { get; set; }

        /// <summary>
        /// Gets or sets the message text submitted by the administrator.
        /// </summary>
        public string Content { get; set; }

        /// <summary>
        /// Gets or sets the execution mode used to process the message.
        /// </summary>
        public NeuCharChatMode Mode { get; set; } = NeuCharChatMode.Simple;
        public int MaxOutputTokens { get; set; }
        public NeuCharChatHarnessOptions HarnessOptions { get; set; } = new();
        [MaxLength(4)]
        public List<NeuCharChatAttachmentInput> Attachments { get; set; } = new();
        [MaxLength(32)]
        public List<PromptReference> PromptReferences { get; set; } = new();
    }
}
