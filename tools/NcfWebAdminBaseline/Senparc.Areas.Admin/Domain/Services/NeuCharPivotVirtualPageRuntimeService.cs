/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharPivotVirtualPageRuntimeService.cs
    File description: Permission-gated virtual page Function execution

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261227
    Change description: v1.2.1-preview.9 Expand administration workflows and shared admin capabilities.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.MultiTenant;
using Senparc.Ncf.Shared.Abstractions.Pivot;
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Areas.Admin.Domain.Services;

/// <summary>Contains the bounded result returned to a virtual page action.</summary>
public sealed record NeuCharPivotVirtualPageExecutionResult(
    bool Success,
    string Code,
    string ErrorMessage,
    string Json);

/// <summary>
/// Executes a virtual-page Function only after resolving the published page,
/// validating its node, binding server-owned values, and applying the existing
/// global Function authorization and output sanitizer.
/// </summary>
public sealed class NeuCharPivotVirtualPageRuntimeService
{
    private readonly NeuCharPivotPageService _pageService;
    private readonly NeuCharPivotVirtualPageService _virtualPageService;
    private readonly NeuCharPivotPageAccessService _pageAccessService;
    private readonly NeuCharPivotGlobalFunctionService _globalFunctionService;
    private readonly RequestTenantInfo _tenantInfo;

    public NeuCharPivotVirtualPageRuntimeService(
        NeuCharPivotPageService pageService,
        NeuCharPivotVirtualPageService virtualPageService,
        NeuCharPivotPageAccessService pageAccessService,
        NeuCharPivotGlobalFunctionService globalFunctionService,
        RequestTenantInfo tenantInfo)
    {
        _pageService = pageService;
        _virtualPageService = virtualPageService;
        _pageAccessService = pageAccessService;
        _globalFunctionService = globalFunctionService;
        _tenantInfo = tenantInfo;
    }

    public async Task<NeuCharPivotVirtualPageExecutionResult> ExecuteAsync(
        string moduleUid,
        string pageKey,
        string nodeId,
        int adminUserId,
        JsonElement suppliedParameters,
        CancellationToken cancellationToken = default)
    {
        var registration = _virtualPageService.GetRegistration(moduleUid, pageKey);
        if (registration == null)
        {
            return Denied("page-registration-missing", "The virtual page registration does not exist.");
        }

        var qualifiedPageKey = registration.GetQualifiedPageKey(moduleUid);
        var published = await _pageService.GetPublishedAsync(
                qualifiedPageKey,
                cancellationToken)
            .ConfigureAwait(false);
        if (published.Page == null || published.Revision == null)
        {
            return Denied("page-not-published", "The virtual page has not been published.");
        }

        var tenantId = _tenantInfo?.Id ?? 0;
        var parsed = PivotPageDefinitionJsonCodec.Parse(
            published.Revision.DefinitionJson,
            tenantId,
            published.Page.AdminUserId);
        var validation = parsed.IsValid
            ? PivotPageDefinitionValidator.ValidatePublishedRuntime(parsed.Definition, tenantId)
            : new PivotPageValidationResult(parsed.Errors);
        if (!validation.IsValid)
        {
            return Denied("page-invalid", "The virtual page definition is invalid.");
        }
        var pageAccess = await _pageAccessService.EvaluateAsync(
                parsed.Definition,
                adminUserId,
                cancellationToken)
            .ConfigureAwait(false);
        if (!pageAccess.Allowed)
        {
            return Denied(pageAccess.Code, pageAccess.Reason);
        }

        var node = FindFunctionNode(parsed.Definition!.Nodes, nodeId);
        if (node == null)
        {
            return Denied("function-node-missing", "The requested Function node does not exist.");
        }

        var parameters = suppliedParameters.ValueKind == JsonValueKind.Undefined
            ? JsonDocument.Parse("{}").RootElement
            : suppliedParameters;
        var bound = NeuCharPivotPublishedFunctionParameterBinder.Bind(
            node,
            tenantId,
            adminUserId,
            parameters,
            allowOwnerBinding: true,
            currentOwnerId: published.Page.AdminUserId);
        if (!bound.Success)
        {
            return Denied(bound.Code, bound.ErrorMessage);
        }

        var execution = await _globalFunctionService.ExecuteAsync(
                node.ModuleUid,
                node.FunctionKey,
                bound.ParametersJson,
                cancellationToken)
            .ConfigureAwait(false);
        if (!execution.Success)
        {
            return Denied("function-execution-denied", execution.ErrorMessage);
        }

        var sanitized = NeuCharPivotPublishedFunctionOutputSanitizer.Sanitize(execution.Data);
        return sanitized.Success
            ? new(true, "executed", "", sanitized.Json)
            : Denied(sanitized.Code, sanitized.ErrorMessage);
    }

    private static PivotPageNode FindFunctionNode(
        System.Collections.Generic.IReadOnlyList<PivotPageNode> nodes,
        string nodeId)
    {
        foreach (var node in nodes ?? Array.Empty<PivotPageNode>())
        {
            if (node.Type == PivotPageNodeType.Function &&
                string.Equals(node.Id, nodeId, StringComparison.Ordinal))
            {
                return node;
            }

            var child = FindFunctionNode(node.Children, nodeId);
            if (child != null)
            {
                return child;
            }
        }
        return null;
    }

    private static NeuCharPivotVirtualPageExecutionResult Denied(
        string code,
        string message) =>
        new(false, code, message, "");
}
