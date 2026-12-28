/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharPivotPublishedPageAppService.cs
    File description: Authenticated tenant-scoped static Pivot page runtime

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261227
    Change description: v1.2.1-preview.9 Expand administration workflows and shared admin capabilities.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Areas.Admin.Domain.Services;
using Senparc.Areas.Admin.OHS.Local;
using Senparc.CO2NET;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Ncf.Shared.Abstractions.Pivot;
using Senparc.Xncf.AreaBase.Admin.Filters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Areas.Admin.OHS.Local.AppService;

/// <summary>
/// Serves published Pivot pages to authenticated tenant users. Visual
/// components are returned as data, while Function nodes are executed only
/// through the separate policy-gated execution endpoint.
/// </summary>
[ApiAuthorize]
public sealed class NeuCharPivotPublishedPageAppService : LocalAppServiceBase
{
    private readonly NeuCharPivotPageService _pageService;
    private readonly NeuCharPivotPageAccessService _pageAccessService;
    private readonly NeuCharPivotPublishedFunctionPolicyService _functionPolicyService;
    private readonly NeuCharPivotPublishedFunctionExecutionService _functionExecutionService;
    private readonly RequestTenantInfo _tenantInfo;

    public NeuCharPivotPublishedPageAppService(
        IServiceProvider serviceProvider,
        NeuCharPivotPageService pageService,
        NeuCharPivotPageAccessService pageAccessService,
        NeuCharPivotPublishedFunctionPolicyService functionPolicyService,
        NeuCharPivotPublishedFunctionExecutionService functionExecutionService,
        RequestTenantInfo tenantInfo)
        : base(serviceProvider)
    {
        _pageService = pageService;
        _pageAccessService = pageAccessService;
        _functionPolicyService = functionPolicyService;
        _functionExecutionService = functionExecutionService;
        _tenantInfo = tenantInfo;
    }

    /// <summary>
    /// Returns a tenant-scoped published page containing only validated
    /// component metadata. Function output is never embedded in this response.
    /// </summary>
    [HttpGet]
    [ApiBind(ApiRequestMethod = CO2NET.WebApi.ApiRequestMethod.Get)]
    public Task<AppResponseBase<NeuCharPivotPublishedPageResponse>> GetPublishedAsync(
        string pageKey) =>
        this.GetResponseAsync<NeuCharPivotPublishedPageResponse>(async (response, logger) =>
        {
            var result = await _pageService.GetPublishedAsync(
                pageKey, CancellationToken).ConfigureAwait(false);
            if (result.Page == null || result.Revision == null)
            {
                throw new NcfExceptionBase("The published Pivot page does not exist.");
            }

            var parsed = PivotPageDefinitionJsonCodec.Parse(
                result.Revision.DefinitionJson,
                _tenantInfo?.Id ?? 0,
                result.Page.AdminUserId);
            var validation = parsed.IsValid
                ? PivotPageDefinitionValidator.ValidatePublishedRuntime(
                    parsed.Definition, _tenantInfo?.Id ?? 0)
                : new PivotPageValidationResult(parsed.Errors);
            if (!validation.IsValid)
            {
                throw new NcfExceptionBase("The published Pivot page is invalid for static runtime.");
            }
            var pageAccess = await _pageAccessService.EvaluateAuthenticatedAsync(
                    parsed.Definition!,
                    GetCurrentAuthenticatedUserId(),
                    CancellationToken)
                .ConfigureAwait(false);
            if (!pageAccess.Allowed)
            {
                throw new NcfExceptionBase(pageAccess.Reason);
            }

            var visibleNodes = await FilterVisibleNodesAsync(
                    parsed.Definition!,
                    _tenantInfo?.Id ?? 0)
                .ConfigureAwait(false);
            return new NeuCharPivotPublishedPageResponse(
                result.Page.Id,
                result.Revision.Id,
                result.Revision.Revision,
                parsed.Definition!.PageKey,
                parsed.Definition.Title,
                visibleNodes.Select(ToNode).ToArray());
        });

    /// <summary>
    /// Performs ordinary-user Function preflight without invoking or returning Function output.
    /// </summary>
    [HttpGet]
    [ApiBind(ApiRequestMethod = CO2NET.WebApi.ApiRequestMethod.Get)]
    public Task<AppResponseBase<NeuCharPivotPublishedFunctionPolicyResult>>
        CanExecutePublishedFunctionAsync(string pageKey, string nodeId) =>
        this.GetResponseAsync<NeuCharPivotPublishedFunctionPolicyResult>(
            async (response, logger) =>
            {
                var result = await _pageService.GetPublishedAsync(
                    pageKey, CancellationToken).ConfigureAwait(false);
                if (result.Page == null || result.Revision == null)
                    throw new NcfExceptionBase("The published Pivot page does not exist.");

                var parsed = PivotPageDefinitionJsonCodec.Parse(
                    result.Revision.DefinitionJson,
                    _tenantInfo?.Id ?? 0,
                    result.Page.AdminUserId);
                if (!parsed.IsValid)
                    throw new NcfExceptionBase("The published Pivot page is invalid.");
                var pageAccess = await _pageAccessService.EvaluateAuthenticatedAsync(
                        parsed.Definition!,
                        GetCurrentAuthenticatedUserId(),
                        CancellationToken)
                    .ConfigureAwait(false);
                if (!pageAccess.Allowed)
                {
                    throw new NcfExceptionBase(pageAccess.Reason);
                }

                return await _functionPolicyService.EvaluateAsync(
                    parsed.Definition!,
                    nodeId,
                    _tenantInfo?.Id ?? 0,
                    CancellationToken).ConfigureAwait(false);
            });

    /// <summary>
    /// Executes one explicitly public tenant-scoped Function through all runtime safety gates.
    /// </summary>
    [HttpPost]
    [ApiBind(ApiRequestMethod = CO2NET.WebApi.ApiRequestMethod.Post)]
    public Task<AppResponseBase<NeuCharPivotPublishedFunctionExecutionResult>>
        ExecutePublishedFunctionAsync(
            string pageKey,
            string nodeId,
            [FromBody] JsonElement parameters) =>
        this.GetResponseAsync<NeuCharPivotPublishedFunctionExecutionResult>(
            (response, logger) => _functionExecutionService.ExecuteAsync(
                pageKey,
                nodeId,
                GetCurrentAuthenticatedUserId(),
                parameters,
                CancellationToken));

    private int GetCurrentAuthenticatedUserId()
    {
        var accessor = ServiceProvider.GetService(
            typeof(Microsoft.AspNetCore.Http.IHttpContextAccessor))
            as Microsoft.AspNetCore.Http.IHttpContextAccessor;
        var user = accessor?.HttpContext?.User;
        var claim = user?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? user?.FindFirst("sub")?.Value;
        return int.TryParse(claim, out var userId) ? userId : 0;
    }

    private static NeuCharPivotPublishedNode ToNode(PivotPageNode node) =>
        new(
            node.Id,
            node.Type.ToString(),
            node.Text,
            node.ModuleUid,
            node.FunctionKey,
            node.RequiredScope,
            node.Bindings,
            node.Properties,
            node.Columns,
            node.Children.Select(ToNode).ToArray());

    private async Task<IReadOnlyList<PivotPageNode>> FilterVisibleNodesAsync(
        PivotPageDefinition definition,
        int tenantId)
    {
        var visibleFunctionIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var functionNode in EnumerateFunctionNodes(definition.Nodes))
        {
            var policy = await _functionPolicyService.EvaluateAsync(
                    definition,
                    functionNode.Id,
                    tenantId,
                    CancellationToken)
                .ConfigureAwait(false);
            if (policy.Allowed)
            {
                visibleFunctionIds.Add(functionNode.Id);
            }
        }

        return FilterNodes(definition.Nodes, visibleFunctionIds);
    }

    private static IEnumerable<PivotPageNode> EnumerateFunctionNodes(
        IEnumerable<PivotPageNode> nodes)
    {
        foreach (var node in nodes ?? Array.Empty<PivotPageNode>())
        {
            if (node.Type == PivotPageNodeType.Function)
            {
                yield return node;
            }
            foreach (var child in EnumerateFunctionNodes(node.Children))
            {
                yield return child;
            }
        }
    }

    private static IReadOnlyList<PivotPageNode> FilterNodes(
        IEnumerable<PivotPageNode> nodes,
        IReadOnlySet<string> visibleFunctionIds)
    {
        var result = new List<PivotPageNode>();
        foreach (var node in nodes ?? Array.Empty<PivotPageNode>())
        {
            if (node.Type == PivotPageNodeType.Function &&
                !visibleFunctionIds.Contains(node.Id))
            {
                continue;
            }
            if (node.Type is PivotPageNodeType.Button
                or PivotPageNodeType.Table
                or PivotPageNodeType.List)
            {
                var sourceProperty = node.Type == PivotPageNodeType.Button
                    ? "functionNodeId"
                    : "sourceNodeId";
                if (node.Properties.TryGetValue(sourceProperty, out var sourceNodeId) &&
                    !string.IsNullOrWhiteSpace(sourceNodeId) &&
                    !visibleFunctionIds.Contains(sourceNodeId))
                {
                    continue;
                }
            }

            if (node.Children.Count == 0)
            {
                result.Add(node);
                continue;
            }

            var children = FilterNodes(node.Children, visibleFunctionIds);
            if (node.Type is PivotPageNodeType.Page
                or PivotPageNodeType.Stack
                or PivotPageNodeType.Grid)
            {
                result.Add(PivotPageNode.Container(
                    node.Id,
                    node.Type,
                    children));
            }
            else if (node.Type == PivotPageNodeType.Card)
            {
                result.Add(PivotPageNode.ComponentNode(
                    node.Id,
                    node.Type,
                    node.Properties,
                    node.Columns,
                    children));
            }
            else
            {
                result.Add(node);
            }
        }
        return result;
    }
}

public sealed record NeuCharPivotPublishedPageResponse(
    int PageId,
    int RevisionId,
    int Revision,
    string PageKey,
    string Title,
    IReadOnlyList<NeuCharPivotPublishedNode> Nodes);

public sealed record NeuCharPivotPublishedNode(
    string Id,
    string Type,
    string? Text,
    string? ModuleUid,
    string? FunctionKey,
    PivotPageScope RequiredScope,
    IReadOnlyDictionary<string, PivotPageValueBinding> Bindings,
    IReadOnlyDictionary<string, string> Properties,
    IReadOnlyList<PivotPageColumn> Columns,
    IReadOnlyList<NeuCharPivotPublishedNode> Children);
