/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: QueryMcpEndpointsRequestHandler.cs
    File description: Related implementation.
    Legacy comment translated to English.

    Created by: Senparc - 20260924

    Modified by: Senparc - 20260924
    Change description: v0.5.6 Updated module behavior and related support.

    Modified by: Senparc - 20261005
    Change description: v0.5.6 0.5.6 feat: add MCP endpoint selection feature in AgentsManager

    Modified by: Senparc - 20261103
    Change description: v0.5.10 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.5.14 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.5.14.2 Expand MCP endpoint gateway, credentials, and tool invocation support.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Expand MCP endpoint gateway, credentials, and tool invocation support.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.EventBus;
using Senparc.Ncf.Shared.Abstractions.Events;
using Senparc.Xncf.MCP.Abstractions;
using Senparc.Xncf.MCP.Abstractions.Events;
using Senparc.Xncf.MCP.Domain.Services;
using Senparc.Xncf.MCP.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.MCP.Application.EventHandlers
{
    /// <summary>
    /// Handles EventBus requests for the currently configured MCP endpoint catalog.
    /// </summary>
    public sealed class QueryMcpEndpointsRequestHandler
        : IIntegrationEventHandler<QueryMcpEndpointsRequest>
    {
        private readonly MCPEndpointService _mcpEndpointService;
        private readonly IEventBus _eventBus;

        /// <summary>
        /// Initializes the MCP endpoint query handler.
        /// </summary>
        /// <param name="mcpEndpointService">The endpoint persistence service.</param>
        /// <param name="eventBus">The bus used to publish the derived response event.</param>
        public QueryMcpEndpointsRequestHandler(
            MCPEndpointService mcpEndpointService,
            IEventBus eventBus)
        {
            _mcpEndpointService = mcpEndpointService;
            _eventBus = eventBus;
        }

        /// <summary>
        /// Loads endpoint metadata, optionally filters to enabled endpoints, and publishes
        /// a response event. Service failures are represented as an unsuccessful response.
        /// </summary>
        /// <param name="event">The endpoint query request.</param>
        /// <param name="cancellationToken">Token used to cancel response publication.</param>
        /// <returns>A task that completes after the response event is published.</returns>
        public async Task Handle(QueryMcpEndpointsRequest @event, CancellationToken cancellationToken)
        {
            QueryMcpEndpointsResponse response;

            try
            {
                var endpoints = await _mcpEndpointService.GetFullListAsync(
                    x => true, "Name asc");

                var list = (endpoints?.ToList() ?? new List<MCPEndpoint>())
                    .Select(MapToInfo)
                    .Where(z => z != null)
                    .ToList();

                if (@event.OnlyEnabled)
                {
                    list = list.Where(z => z.Enabled).ToList();
                }

                response = new QueryMcpEndpointsResponse(
                    @event.RequestId,
                    true,
                    null,
                    list.ToArray());
            }
            catch (Exception ex)
            {
                response = new QueryMcpEndpointsResponse(
                    @event.RequestId,
                    false,
                    ex.Message,
                    Array.Empty<McpEndpointInfo>());
            }

            await _eventBus.PublishDerivedAsync(response, @event, cancellationToken);
        }

        /// <summary>
        /// Maps a persisted endpoint entity into the EventBus response contract.
        /// </summary>
        /// <param name="entity">The persisted endpoint entity.</param>
        /// <returns>The response DTO, or <see langword="null"/> for a null entity.</returns>
        private static McpEndpointInfo MapToInfo(MCPEndpoint entity)
        {
            if (entity == null)
            {
                return null;
            }

            return new McpEndpointInfo(
                entity.Id,
                entity.Name,
                entity.Endpoint,
                entity.EndpointType,
                entity.ProtocolVersion,
                entity.Description,
                entity.Enabled,
                entity.LastTestedTime,
                entity.LastTestResult,
                entity.LastToolCount);
        }
    }
}
