/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: BuildXncfAppService.Preview.cs
    File description: Related implementation.

    Created by: Senparc - 20260801

    Modified by: Senparc - 20260804
    Change description: v0.39.0-preview8 Updated module behavior and related support.

    Modified by: Senparc - 20260815
    Change description: v0.41.0 Updated module behavior and related support.

    Modified by: Senparc - 20260822
    Change description: v0.41.0 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.41.7 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.41.10 Localized XNCF Builder tools and template surfaces

    Modified by: Senparc - 20261127
    Change description: v0.42.0.0 add MCP endpoint gateway and tool invocation contracts

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Applied standardized copyright headers, XML documentation, and localization metadata across touch...

----------------------------------------------------------------*/

using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Ncf.XncfBase.FunctionRenders;
using Senparc.Xncf.XncfBuilder.Domain.Services.Preview;
using Senparc.Xncf.XncfBuilder.OHS.PL;
using System;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Senparc.Xncf.XncfBuilder.OHS.Local
{
    public partial class BuildXncfAppService
    {
        // This legacy preview starts a child process from the supplied host source tree. It is
        // intentionally excluded from AI; development jobs preview only their isolated snapshot.
        /// <summary>
        /// Starts a legacy host-tree preview and returns its session information.
        /// </summary>
        /// <param name="request">The solution, module, port, timeout, and environment request.</param>
        /// <returns>A string response containing preview status or an error.</returns>
        [FunctionRender(typeof(XncfBuilderResource), "Function.XncfBuilder.Preview.Name", "Function.XncfBuilder.Preview.Description", typeof(Register), AllowAiInvocation = false)]
        public async Task<StringAppResponse> Preview(BuildXncf_PreviewRequest request)
        {
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                if (request == null)
                {
                    response.Success = false;
                    response.Data = XncfBuilderResource.Get("XncfBuilder.Preview.RequestMissing");
                    return null;
                }

                try
                {
                    var previewService = ServiceProvider.GetRequiredService<IXncfPreviewService>();
                    //Legacy comment translated to English.
                    var ambientTenant = ServiceProvider.GetRequiredService<RequestTenantInfo>();
                    var session = await previewService.StartAsync(
                        new XncfPreviewStartOptions
                        {
                            SolutionFilePath = request.SlnFilePath,
                            ModuleProjectName = request.ModuleProjectName,
                            Port = request.Port,
                            StartupTimeoutSeconds = request.StartupTimeoutSeconds,
                            EnvironmentName = request.EnvironmentName
                        },
                        message => logger.Append(message),
                        this.CancellationToken,
                        ambientTenant).ConfigureAwait(false);

                    response.Success = true;
                    response.Data = BuildPreviewStartedHtml(
                        session,
                        previewService.GetPersistenceStatus());
                }
                catch (Exception ex)
                {
                    response.Success = false;
                    response.StateCode = 101;
                    response.ErrorMessage = ex.Message;
                    response.Data = WebUtility.HtmlEncode(ex.Message);
                    logger.Append($"Preview Exception: {ex.Message}");
                }

                return null;
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Returns formatted status for active and recent preview sessions.
        /// </summary>
        /// <param name="request">The optional request controlling recent-output inclusion.</param>
        /// <returns>A string response containing HTML-safe preview status.</returns>
        [FunctionRender(typeof(XncfBuilderResource), "Function.XncfBuilder.PreviewStatus.Name", "Function.XncfBuilder.PreviewStatus.Description", typeof(Register))]
        public async Task<StringAppResponse> PreviewStatus(BuildXncf_PreviewStatusRequest request)
        {
            return await this.GetStringResponseAsync((response, logger) =>
            {
                var previewService = ServiceProvider.GetRequiredService<IXncfPreviewService>();
                var sessions = previewService.GetSessions(request?.IncludeOutput == true);
                var persistenceStatus = previewService.GetPersistenceStatus();
                response.Success = true;
                var html = new StringBuilder();
                AppendPersistenceWarning(html, persistenceStatus);

                if (sessions.Count == 0)
                {
                    html.Append(WebUtility.HtmlEncode(
                        XncfBuilderResource.Get("XncfBuilder.Preview.NoSessions")));
                    response.Data = html.ToString();
                    return Task.FromResult<string>(null);
                }

                foreach (var session in sessions)
                {
                    html.Append("<p><strong>")
                        .Append(WebUtility.HtmlEncode(session.ModuleProjectName))
                        .Append("</strong><br />")
                        .Append(WebUtility.HtmlEncode(session.SessionId))
                        .Append("<br />")
                        .Append(WebUtility.HtmlEncode(XncfPreviewPresentation.GetStageLabel(session.Stage)))
                        .Append(" · ")
                        .Append(session.ProgressPercent)
                        .Append("%<br />")
                        .Append(WebUtility.HtmlEncode(session.StatusMessage))
                        .Append("<br />Host: ")
                        .Append(WebUtility.HtmlEncode(XncfPreviewPresentation.GetHostStatusLabel(session.HostStatus)));

                    if (!string.IsNullOrWhiteSpace(session.ErrorMessage))
                    {
                        html.Append("<br /><span style=\"color:#c00\">")
                            .Append(WebUtility.HtmlEncode(session.ErrorMessage))
                            .Append("</span>");
                    }

                    if (!string.IsNullOrWhiteSpace(session.Url))
                    {
                        html.Append("<br /><a href=\"")
                            .Append(WebUtility.HtmlEncode(session.Url))
                            .Append("\" target=\"_blank\" rel=\"noopener noreferrer\">")
                            .Append(WebUtility.HtmlEncode(session.Url))
                            .Append("</a>");
                    }

                    if (session.ProcessId > 0)
                    {
                        html.Append("<br />PID ").Append(session.ProcessId);
                    }

                    if (!string.IsNullOrWhiteSpace(session.SolutionFilePath))
                    {
                        html.Append("<br />Source solution: ")
                            .Append(WebUtility.HtmlEncode(session.SolutionFilePath));
                    }

                    if (!string.IsNullOrWhiteSpace(session.PublishDirectory))
                    {
                        html.Append("<br />Published preview directory: ")
                            .Append(WebUtility.HtmlEncode(session.PublishDirectory));
                    }

                    if (session.ProcessStartedAt.HasValue)
                    {
                        html.Append("<br />Host started: ")
                            .Append(WebUtility.HtmlEncode(session.ProcessStartedAt.Value.ToString("O")));
                    }

                    if (session.HealthyAt.HasValue)
                    {
                        html.Append("<br />Host healthy: ")
                            .Append(WebUtility.HtmlEncode(session.HealthyAt.Value.ToString("O")));
                    }

                    if (session.ExitCode.HasValue)
                    {
                        html.Append("<br />ExitCode: ").Append(session.ExitCode.Value);
                    }

                    if (!string.IsNullOrWhiteSpace(session.SourceFingerprint))
                    {
                        html.Append("<br />Source SHA-256: ")
                            .Append(WebUtility.HtmlEncode(session.SourceFingerprint));
                    }

                    if (!string.IsNullOrWhiteSpace(session.ModuleAssemblySha256))
                    {
                        html.Append("<br />Module DLL SHA-256: ")
                            .Append(WebUtility.HtmlEncode(session.ModuleAssemblySha256));
                    }

                    html.Append("</p>");

                    if (!string.IsNullOrWhiteSpace(session.RecentOutput))
                    {
                        html.Append("<pre>")
                            .Append(WebUtility.HtmlEncode(session.RecentOutput))
                            .Append("</pre>");
                    }
                }

                response.Data = html.ToString();
                return Task.FromResult<string>(null);
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Stops a preview session by identifier.
        /// </summary>
        /// <param name="request">The preview session identifier.</param>
        /// <returns>A string response indicating whether the session was stopped.</returns>
        [FunctionRender(typeof(XncfBuilderResource), "Function.XncfBuilder.StopPreview.Name", "Function.XncfBuilder.StopPreview.Description", typeof(Register), AllowAiInvocation = false)]
        public async Task<StringAppResponse> StopPreview(BuildXncf_StopPreviewRequest request)
        {
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                if (string.IsNullOrWhiteSpace(request?.SessionId))
                {
                    response.Success = false;
                    response.Data = XncfBuilderResource.Get("XncfBuilder.Preview.SessionRequired");
                    return null;
                }

                var previewService = ServiceProvider.GetRequiredService<IXncfPreviewService>();
                var stopped = await previewService.StopAsync(
                    request.SessionId,
                    message => logger.Append(message),
                    this.CancellationToken).ConfigureAwait(false);
                response.Success = stopped;
                response.Data = stopped
                    ? XncfBuilderResource.Get("XncfBuilder.Preview.StopSucceeded")
                    : XncfBuilderResource.Get("XncfBuilder.Preview.SessionNotFound");
                return null;
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Builds an HTML-safe success summary for a newly started preview.
        /// </summary>
        /// <param name="session">The preview session information.</param>
        /// <param name="persistenceStatus">The persistence availability status.</param>
        /// <returns>The rendered summary.</returns>
        private static string BuildPreviewStartedHtml(
            XncfPreviewSessionInfo session,
            XncfPreviewPersistenceInfo persistenceStatus)
        {
            var url = WebUtility.HtmlEncode(session.Url);
            var html = new StringBuilder();
            AppendPersistenceWarning(html, persistenceStatus);
            html.Append(XncfBuilderResource.Get("XncfBuilder.Preview.StartSucceeded"))
                .Append("<br />")
                .Append($"Session: {WebUtility.HtmlEncode(session.SessionId)}<br />")
                .Append($"{WebUtility.HtmlEncode(XncfPreviewPresentation.GetStageLabel(session.Stage))} · {session.ProgressPercent}%<br />")
                .Append($"Host: {WebUtility.HtmlEncode(XncfPreviewPresentation.GetHostStatusLabel(session.HostStatus))}<br />")
                .Append($"PID: {session.ProcessId}<br />")
                .Append($"Source SHA-256: {WebUtility.HtmlEncode(session.SourceFingerprint)}<br />")
                .Append($"Module DLL SHA-256: {WebUtility.HtmlEncode(session.ModuleAssemblySha256)}<br />")
                .Append($"<a href=\"{url}\" target=\"_blank\" rel=\"noopener noreferrer\">{url}</a>");
            return html.ToString();
        }

        /// <summary>
        /// Adds a warning when preview persistence is unavailable.
        /// </summary>
        /// <param name="html">The output builder.</param>
        /// <param name="persistenceStatus">The persistence status.</param>
        private static void AppendPersistenceWarning(
            StringBuilder html,
            XncfPreviewPersistenceInfo persistenceStatus)
        {
            if (persistenceStatus?.IsAvailable != false)
            {
                return;
            }

            html.Append("<p style=\"color:#b26a00\"><strong>持久化未就绪：</strong>")
                .Append(WebUtility.HtmlEncode(persistenceStatus.StatusMessage))
                .Append("</p>");
        }
    }
}
