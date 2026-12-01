using Senparc.Ncf.Service;
using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Xncf.SystemManager.ACL.Repository;
using Senparc.Xncf.SystemManager.Domain.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.SystemManager.Domain.Services;

public sealed class LoopFeedbackService : ServiceBase<LoopFeedback>
{
    public LoopFeedbackService(ILoopFeedbackRepository repository, IServiceProvider serviceProvider)
        : base(repository, serviceProvider) { }

    public async Task<LoopFeedback> CreateAsync(LoopFeedbackRecord record)
    {
        var entity = new LoopFeedback(record);
        await SaveObjectAsync(entity).ConfigureAwait(false);
        return entity;
    }

    /// <summary>Loads recent feedback for the current tenant and owner boundary.</summary>
    public async Task<IReadOnlyList<LoopFeedback>> GetRecentAsync(
        int ownerId,
        int maxCount = 100)
    {
        var items = await GetFullListAsync(
                item => item.OwnerId == ownerId,
                item => item.ObservedAt,
                Senparc.Ncf.Core.Enums.OrderingType.Descending)
            .ConfigureAwait(false);
        return items.Take(Math.Clamp(maxCount, 1, 500)).ToArray();
    }
}
