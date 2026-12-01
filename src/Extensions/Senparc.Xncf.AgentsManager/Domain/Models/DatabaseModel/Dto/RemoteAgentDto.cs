/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: RemoteAgentDto.cs
    File description: data model, DTO, and mapping definitions

    Created by: Senparc - 20260812

    Modified by: Senparc - 20260813
    Change description: v0.15.0-preview11 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.19.4 Localized agent management and task surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.0.0 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Add admin chat-tool task orchestration and MCP-aware chat improvements.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models;

namespace Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models.Dto
{
    public class RemoteAgentDto : DtoBase<int>
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public bool Enable { get; set; } = true;
        public RemoteAgentProtocol Protocol { get; set; } = RemoteAgentProtocol.A2A;
        public string AgentCardUrl { get; set; }
        public RemoteAgentAuthenticationMode AuthenticationMode { get; set; }
        public string AuthHeaderName { get; set; }
        public string AuthSecretKey { get; set; }
        public int TimeoutSeconds { get; set; } = 60;
        public RemoteAgentConnectionStatus ConnectionStatus { get; set; }
        public System.DateTime? LastHealthCheckAt { get; set; }
        public string LastHealthCheckMessage { get; set; }

        /// <summary>
        /// Initializes an empty remote-Agent DTO for binding.
        /// </summary>
        public RemoteAgentDto() { }

        /// <summary>
        /// Projects a persisted remote-Agent entity into a transport DTO.
        /// </summary>
        /// <param name="remoteAgent">The remote-Agent entity to project.</param>
        public RemoteAgentDto(RemoteAgent remoteAgent)
        {
            Id = remoteAgent.Id;
            Name = remoteAgent.Name;
            Description = remoteAgent.Description;
            Enable = remoteAgent.Enable;
            Protocol = remoteAgent.Protocol;
            AgentCardUrl = remoteAgent.AgentCardUrl;
            AuthenticationMode = remoteAgent.AuthenticationMode;
            AuthHeaderName = remoteAgent.AuthHeaderName;
            AuthSecretKey = remoteAgent.AuthSecretKey;
            TimeoutSeconds = remoteAgent.TimeoutSeconds;
            ConnectionStatus = remoteAgent.ConnectionStatus;
            LastHealthCheckAt = remoteAgent.LastHealthCheckAt;
            LastHealthCheckMessage = remoteAgent.LastHealthCheckMessage;
        }
    }

    public class ChatGroupRemoteMemberDto : DtoBase<int>
    {
        public string UID { get; set; }
        public int ChatGroupId { get; set; }
        public int RemoteAgentId { get; set; }
        public bool Enable { get; set; } = true;
        public ChatGroupContextSharingMode? ContextSharingMode { get; set; }
        public RemoteAgentDto RemoteAgentDto { get; set; }

        /// <summary>
        /// Initializes an empty remote-membership DTO for binding.
        /// </summary>
        public ChatGroupRemoteMemberDto() { }

        /// <summary>
        /// Projects a persisted remote ChatGroup membership into a DTO.
        /// </summary>
        /// <param name="member">The membership entity to project.</param>
        public ChatGroupRemoteMemberDto(ChatGroupRemoteMember member)
        {
            Id = member.Id;
            UID = member.UID;
            ChatGroupId = member.ChatGroupId;
            RemoteAgentId = member.RemoteAgentId;
            Enable = member.Enable;
            ContextSharingMode = member.ContextSharingMode;
            RemoteAgentDto = member.RemoteAgent == null ? null : new RemoteAgentDto(member.RemoteAgent);
        }
    }
}
