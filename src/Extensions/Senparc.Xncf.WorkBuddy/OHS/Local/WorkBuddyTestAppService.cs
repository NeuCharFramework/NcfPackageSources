using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.AreaBase.Admin.Filters;
using Senparc.Ncf.Core.AppServices;
using Senparc.AI.WorkBuddy;
using Senparc.Xncf.WorkBuddy.Domain.Services;

namespace Senparc.Xncf.WorkBuddy.OHS.Local;

[AdminAuthorize("AdminSuperAdmin")]
public sealed class WorkBuddyTestAppService(
    IServiceProvider serviceProvider,
    WorkBuddyRunService runs) : AppServiceBase(serviceProvider)
{
    private readonly WorkBuddyRunService _runs = runs;

    public async Task<WorkBuddyCapabilities> TestAsync(
        WorkBuddyConnectionOptions options,
        CancellationToken cancellationToken = default)
        => await _runs.TestAsync(options, cancellationToken).ConfigureAwait(false);

    public async Task<WorkBuddyRunSnapshot> RunAsync(
        WorkBuddyConnectionOptions options,
        string prompt,
        string? sessionId,
        string? workingDirectory,
        CancellationToken cancellationToken = default)
        => await _runs.StartAsync(
            options,
            new WorkBuddyRunRequest
            {
                Prompt = prompt,
                SessionId = sessionId,
                WorkingDirectory = workingDirectory
            },
            cancellationToken: cancellationToken).ConfigureAwait(false);

    public Task<WorkBuddyRunSnapshot?> GetAsync(
        string runId,
        CancellationToken cancellationToken = default)
        => _runs.GetAsync(runId, cancellationToken: cancellationToken);

    public Task<bool> CancelAsync(
        string runId,
        CancellationToken cancellationToken = default)
        => _runs.CancelAsync(runId, cancellationToken: cancellationToken);

    public Task<IReadOnlyList<WorkBuddySessionInfo>> SessionsAsync(
        WorkBuddyConnectionOptions options,
        CancellationToken cancellationToken = default)
        => _runs.ListSessionsAsync(options, cancellationToken);
}
