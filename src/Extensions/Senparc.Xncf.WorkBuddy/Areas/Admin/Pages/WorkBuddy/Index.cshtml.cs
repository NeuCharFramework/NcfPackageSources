using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.AreaBase.Admin.Filters;
using Senparc.Ncf.Service;
using Senparc.Xncf.WorkBuddy.Domain.Services;

namespace Senparc.Xncf.WorkBuddy.Areas.Admin.Pages.WorkBuddy;

[AdminAuthorize("AdminSuperAdmin")]
public sealed class Index(
    Lazy<XncfModuleService> xncfModuleService,
    WorkBuddyRunService runs) : Senparc.Ncf.AreaBase.Admin.AdminXncfModulePageModelBase(xncfModuleService)
{
    private readonly WorkBuddyRunService _runs = runs;

    public string InitialRunId { get; private set; } = string.Empty;

    public void OnGet(string? runId = null)
    {
        _ = XncfRegister;
        InitialRunId = runId?.Trim() ?? string.Empty;
    }

    public async Task<IActionResult> OnPostTestAsync(
        [FromBody] WorkBuddyConnectionInput input)
    {
        try
        {
            var result = await _runs.TestAsync(input.ToOptions(), HttpContext.RequestAborted)
                .ConfigureAwait(false);
            return new JsonResult(new { success = true, capabilities = result });
        }
        catch (Exception exception)
        {
            return new JsonResult(new { success = false, message = exception.Message });
        }
    }

    public async Task<IActionResult> OnPostRunAsync(
        [FromBody] WorkBuddyRunInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Prompt))
        {
            return new JsonResult(new { success = false, message = "Prompt is required." });
        }

        try
        {
            var run = await _runs.StartAsync(
                    input.ToOptions(),
                    new Senparc.AI.WorkBuddy.WorkBuddyRunRequest
                    {
                        Prompt = input.Prompt.Trim(),
                        SessionId = input.SessionId,
                        WorkingDirectory = input.WorkingDirectory
                    },
                    cancellationToken: HttpContext.RequestAborted)
                .ConfigureAwait(false);
            return new JsonResult(new { success = true, run });
        }
        catch (Exception exception)
        {
            return new JsonResult(new { success = false, message = exception.Message });
        }
    }

    public async Task<IActionResult> OnGetStatusAsync(string runId)
    {
        var run = await _runs.GetAsync(runId, cancellationToken: HttpContext.RequestAborted).ConfigureAwait(false);
        return run == null
            ? new JsonResult(new { success = false, message = "Run not found." })
            : new JsonResult(new { success = true, run });
    }

    public async Task<IActionResult> OnPostCancelAsync(
        [FromBody] WorkBuddyRunIdInput input)
    {
        var cancelled = await _runs.CancelAsync(input.RunId, cancellationToken: HttpContext.RequestAborted).ConfigureAwait(false);
        return new JsonResult(new { success = cancelled, cancelled });
    }

    public async Task<IActionResult> OnPostSessionsAsync(
        [FromBody] WorkBuddyConnectionInput input)
    {
        try
        {
            var sessions = await _runs.ListSessionsAsync(input.ToOptions(), HttpContext.RequestAborted)
                .ConfigureAwait(false);
            return new JsonResult(new { success = true, sessions });
        }
        catch (Exception exception)
        {
            return new JsonResult(new { success = false, message = exception.Message });
        }
    }
}

public class WorkBuddyConnectionInput
{
    public string? BaseAddress { get; set; }
    public string? ApiPrefix { get; set; }
    public string? BearerToken { get; set; }
    public int TimeoutSeconds { get; set; } = 60;

    public WorkBuddyConnectionOptions ToOptions() => new()
    {
        BaseAddress = string.IsNullOrWhiteSpace(BaseAddress) ? "http://127.0.0.1:8080" : BaseAddress.Trim(),
        ApiPrefix = string.IsNullOrWhiteSpace(ApiPrefix) ? "/api/v1" : ApiPrefix.Trim(),
        BearerToken = BearerToken,
        TimeoutSeconds = TimeoutSeconds <= 0 ? 60 : TimeoutSeconds
    };
}

public sealed class WorkBuddyRunInput : WorkBuddyConnectionInput
{
    public string Prompt { get; set; } = string.Empty;
    public string? SessionId { get; set; }
    public string? WorkingDirectory { get; set; }
}

public sealed class WorkBuddyRunIdInput
{
    public string RunId { get; set; } = string.Empty;
}
