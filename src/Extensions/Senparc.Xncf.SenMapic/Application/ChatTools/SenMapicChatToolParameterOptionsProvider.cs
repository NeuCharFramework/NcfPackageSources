/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: SenMapicChatToolParameterOptionsProvider.cs
    File description: Supplies available crawl IDs to the Admin Chat command picker.

    Created by: Senparc - 20270102

----------------------------------------------------------------*/

using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Ncf.XncfBase.ChatTools;
using Senparc.Xncf.SenMapic.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.SenMapic.Application.ChatTools
{
    public sealed class SenMapicChatToolParameterOptionsProvider(
        SenMapicTaskService taskService,
        IAdminWorkContextProvider adminWorkContextProvider) : IChatToolParameterOptionsProvider
    {
        public async Task<IReadOnlyCollection<ChatToolParameterOption>> GetOptionsAsync(
            ChatToolParameterOptionsRequest request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var query = request.Query?.Trim();
            var limit = Math.Clamp(request.Limit, 1, 100);
            if (string.Equals(request.Parameter, "runId", StringComparison.OrdinalIgnoreCase))
            {
                var ownerId = adminWorkContextProvider.GetAdminWorkContext().AdminUserId;
                return SenMapicManualCrawlContentStore.GetCompletedOptions(ownerId, query, limit)
                    .Select(run => new ChatToolParameterOption
                    {
                        Value = run.RunId,
                        Label = $"Manual crawl {run.CreatedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss}",
                        Description = $"Run ID: {run.RunId}",
                        Keywords = run.RunId
                    })
                    .ToArray();
            }

            var tasks = await taskService.GetObjectListAsync(
                0,
                0,
                task => task.Status == SenMapicTaskStatus.Completed || task.Status == SenMapicTaskStatus.Stopped,
                task => task.Id,
                Ncf.Core.Enums.OrderingType.Descending).ConfigureAwait(false);

            return tasks
                .Where(task => string.IsNullOrWhiteSpace(query)
                    || task.Id.ToString().Contains(query, StringComparison.OrdinalIgnoreCase)
                    || task.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || task.StartUrl.Contains(query, StringComparison.OrdinalIgnoreCase))
                .Take(limit)
                .Select(task => new ChatToolParameterOption
                {
                    Value = task.Id.ToString(),
                    Label = task.Name,
                    Description = $"#{task.Id} · {task.Status} · {task.StartUrl}",
                    Keywords = $"{task.Id} {task.Name} {task.StartUrl}"
                })
                .ToArray();
        }
    }
}
