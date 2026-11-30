/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinClawMessageDispatcher.cs
    File description: WeixinClawMessageDispatcher.cs implementation and project behavior.

    Created by: Senparc - 20260920

    Modified by: Senparc - 20261005
    Change description: v0.24.9 0.24.9 Merge branch 'Developer-MAF-V3-Spark' of https://github.com/NeuCharFramework/NcfPackageSources into Developer-MAF-V3-Spark

    Modified by: Senparc - 20261103
    Change description: v0.24.16 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.25.1 Localized Weixin account and administration surfaces

    Modified by: Senparc - 20261127
    Change description: v0.25.1.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.WeixinClaw;

public sealed class WeixinClawMessageDispatcher
{
    private readonly IEnumerable<IWeixinClawMessageHandler> _handlers;

    /// <summary>
    /// Initializes the ordered message-handler dispatcher.
    /// </summary>
    /// <param name="handlers">Handlers invoked sequentially for each received message.</param>
    /// <summary>
    /// Initializes a dispatcher with the ordered inbound message handlers.
    /// </summary>
    /// <param name="handlers">Handlers considered for each received message.</param>
    public WeixinClawMessageDispatcher(IEnumerable<IWeixinClawMessageHandler> handlers)
    {
        _handlers = handlers;
    }

    /// <summary>
    /// Dispatches one received message to every registered handler in enumeration order.
    /// </summary>
    /// <param name="context">The received message context.</param>
    /// <param name="cancellationToken">Token used to cancel handler execution.</param>
    public async Task DispatchAsync(
        WeixinClawMessageReceivedContext context,
        CancellationToken cancellationToken = default)
    {
        foreach (var handler in _handlers)
        {
            await handler.HandleAsync(context, cancellationToken).ConfigureAwait(false);
        }
    }
}
