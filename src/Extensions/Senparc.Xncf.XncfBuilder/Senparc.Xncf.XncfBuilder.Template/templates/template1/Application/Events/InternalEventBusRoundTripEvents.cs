/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: InternalEventBusRoundTripEvents.cs
    File description: template internal EventBus request-response round-trip events

    Created by: Senparc - 20260725

    Modified by: Senparc - 20260726
    Change description: v1.1.0 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v1.1.15 Localized XNCF Builder tools and template surfaces

    Modified by: Senparc - 20261124
    Change description: v1.1.15 Integrated localization, tooling, and runtime improvements across the module.

    Modified by: Senparc - 20261206
    Change description: v1.1.17 Integrate localization, tooling, and runtime improvements across the module

----------------------------------------------------------------*/

using Senparc.Ncf.Shared.Abstractions.Events;
using System;

namespace Template_OrgName.Xncf.Template_XncfName.Application.Events
{
    /// <summary>
    /// Represents the Internal Event Bus Round Trip Request.
    /// </summary>
    public sealed record InternalEventBusRoundTripRequest(DateTime SentAtUtc)
        : IntegrationRequest<InternalEventBusRoundTripResponse>;

    /// <summary>
    /// Represents the Internal Event Bus Round Trip Response.
    /// </summary>
    public sealed record InternalEventBusRoundTripResponse(
        Guid RequestId,
        DateTime SentAtUtc,
        DateTime HandledAtUtc)
        : IntegrationResponse(RequestId);
}
