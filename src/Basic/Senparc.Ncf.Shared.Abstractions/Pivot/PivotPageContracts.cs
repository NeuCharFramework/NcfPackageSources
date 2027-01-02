/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: PivotPageContracts.cs
    File description: Safe NeuCharPivot page DSL contracts and validator

    Created by: Senparc - 20261201

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.4 Extend Senparc.Ncf.Shared.Abstractions capabilities and integration behavior.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Senparc.Ncf.Shared.Abstractions.Pivot;

/// <summary>Identifies the supported nodes in the safe Pivot page DSL.</summary>
public enum PivotPageNodeType
{
    Page,
    Stack,
    Grid,
    Card,
    Text,
    Function,
    Table,
    List,
    Input,
    Button,
    Alert
}

/// <summary>Identifies where a Function binding may obtain a value.</summary>
public enum PivotPageValueSource
{
    Literal,
    CurrentTenantId,
    CurrentOwnerId,
    CurrentUserId,
    PageParameter
}

/// <summary>Describes the minimum scope a page Function must preserve.</summary>
[Flags]
public enum PivotPageScope
{
    None = 0,
    Tenant = 1,
    Owner = 2,
    Object = 4
}

/// <summary>
/// Describes who may open a published virtual page. Empty lists mean that the
/// page uses the enclosing authenticated-admin policy without extra filtering.
/// </summary>
public sealed record PivotPageAccessPolicy
{
    public IReadOnlyList<string> RoleCodes { get; init; } =
        Array.Empty<string>();

    public IReadOnlyList<string> PermissionCodes { get; init; } =
        Array.Empty<string>();

    public IReadOnlyList<int> UserIds { get; init; } =
        Array.Empty<int>();

    public bool IsUnrestricted =>
        RoleCodes.Count == 0
        && PermissionCodes.Count == 0
        && UserIds.Count == 0;

    public static PivotPageAccessPolicy Create(
        IEnumerable<string>? roleCodes,
        IEnumerable<string>? permissionCodes,
        IEnumerable<int>? userIds) =>
        new()
        {
            RoleCodes = NormalizeCodes(roleCodes),
            PermissionCodes = NormalizeCodes(permissionCodes),
            UserIds = (userIds ?? Array.Empty<int>())
                .Where(value => value > 0)
                .Distinct()
                .ToArray()
        };

    private static IReadOnlyList<string> NormalizeCodes(
        IEnumerable<string>? values) =>
        (values ?? Array.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
}

/// <summary>Describes one safe value binding passed to a page Function.</summary>
public sealed record PivotPageValueBinding
{
    public PivotPageValueSource Source { get; }
    public string? Value { get; }

    private PivotPageValueBinding(PivotPageValueSource source, string? value)
    {
        Source = source;
        Value = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    /// <summary>Creates a literal value binding.</summary>
    public static PivotPageValueBinding Literal(string value) =>
        new(PivotPageValueSource.Literal, value);

    /// <summary>Creates a binding resolved from the current tenant.</summary>
    public static PivotPageValueBinding CurrentTenantId() =>
        new(PivotPageValueSource.CurrentTenantId, null);

    /// <summary>Creates a binding resolved from the current owner.</summary>
    public static PivotPageValueBinding CurrentOwnerId() =>
        new(PivotPageValueSource.CurrentOwnerId, null);

    /// <summary>Creates a binding resolved from the current authenticated user.</summary>
    public static PivotPageValueBinding CurrentUserId() =>
        new(PivotPageValueSource.CurrentUserId, null);

    /// <summary>Creates a binding resolved from a declared page parameter.</summary>
    public static PivotPageValueBinding PageParameter(string parameterName) =>
        new(PivotPageValueSource.PageParameter, parameterName);
}

/// <summary>Describes one safe table column in a portable page definition.</summary>
public sealed record PivotPageColumn(
    string Key,
    string Label,
    int? Width = null,
    bool Sortable = false);

/// <summary>Describes one node in a safe Pivot page component tree.</summary>
public sealed record PivotPageNode
{
    public string Id { get; }
    public PivotPageNodeType Type { get; }
    public string? Text { get; }
    public string? ModuleUid { get; }
    public string? FunctionKey { get; }
    public PivotPageScope RequiredScope { get; }
    public IReadOnlyDictionary<string, PivotPageValueBinding> Bindings { get; }
    public IReadOnlyDictionary<string, string> Properties { get; }
    public IReadOnlyList<PivotPageColumn> Columns { get; }
    public IReadOnlyList<PivotPageNode> Children { get; }

    private PivotPageNode(
        string id,
        PivotPageNodeType type,
        string? text,
        string? moduleUid,
        string? functionKey,
        PivotPageScope requiredScope,
        IReadOnlyDictionary<string, PivotPageValueBinding>? bindings,
        IReadOnlyDictionary<string, string>? properties,
        IReadOnlyList<PivotPageColumn>? columns,
        IReadOnlyList<PivotPageNode>? children)
    {
        Id = NormalizeRequired(id, nameof(id));
        Type = type;
        Text = Normalize(text);
        ModuleUid = Normalize(moduleUid);
        FunctionKey = Normalize(functionKey);
        RequiredScope = requiredScope;
        Bindings = new Dictionary<string, PivotPageValueBinding>(
            bindings ?? new Dictionary<string, PivotPageValueBinding>(),
            StringComparer.OrdinalIgnoreCase);
        Properties = new Dictionary<string, string>(
            properties ?? new Dictionary<string, string>(),
            StringComparer.OrdinalIgnoreCase);
        Columns = (columns ?? Array.Empty<PivotPageColumn>()).ToArray();
        Children = (children ?? Array.Empty<PivotPageNode>()).ToArray();
    }

    /// <summary>Creates a container node with child nodes.</summary>
    public static PivotPageNode Container(
        string id,
        PivotPageNodeType type,
        IEnumerable<PivotPageNode>? children = null) =>
        type is PivotPageNodeType.Page
            or PivotPageNodeType.Stack
            or PivotPageNodeType.Grid
            ? new(id, type, null, null, null, PivotPageScope.None, null, null, null, children?.ToArray())
            : throw new ArgumentException("The node type must be a container.", nameof(type));

    /// <summary>Creates an escaped text node.</summary>
    public static PivotPageNode TextNode(string id, string text) =>
        new(id, PivotPageNodeType.Text, text, null, null, PivotPageScope.None, null, null, null, null);

    /// <summary>Creates a Function node with explicit scope and safe value bindings.</summary>
    public static PivotPageNode FunctionNode(
        string id,
        string moduleUid,
        string functionKey,
        PivotPageScope requiredScope,
        IReadOnlyDictionary<string, PivotPageValueBinding>? bindings = null) =>
        new(id, PivotPageNodeType.Function, null, moduleUid, functionKey, requiredScope, bindings, null, null, null);

    /// <summary>Creates a bounded visual component node.</summary>
    public static PivotPageNode ComponentNode(
        string id,
        PivotPageNodeType type,
        IReadOnlyDictionary<string, string>? properties = null,
        IReadOnlyList<PivotPageColumn>? columns = null,
        IReadOnlyList<PivotPageNode>? children = null) =>
        type is PivotPageNodeType.Card
            or PivotPageNodeType.Table
            or PivotPageNodeType.List
            or PivotPageNodeType.Input
            or PivotPageNodeType.Button
            or PivotPageNodeType.Alert
            ? new(id, type, null, null, null, PivotPageScope.None, null, properties, columns, children)
            : throw new ArgumentException("The node type must be a visual component.", nameof(type));

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NormalizeRequired(string value, string parameterName) =>
        Normalize(value) ?? throw new ArgumentException("A page node id is required.", parameterName);
}

/// <summary>Describes a tenant/owner-bound safe Pivot page definition.</summary>
public sealed record PivotPageDefinition
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; }
    public string PageKey { get; }
    public string Title { get; }
    public int TenantId { get; }
    public int OwnerId { get; }
    public PivotPageAccessPolicy AccessPolicy { get; }
    public IReadOnlyList<string> Parameters { get; }
    public IReadOnlyList<PivotPageNode> Nodes { get; }

    private PivotPageDefinition(
        string pageKey,
        string title,
        int tenantId,
        int ownerId,
        PivotPageAccessPolicy? accessPolicy,
        IEnumerable<string>? parameters,
        IEnumerable<PivotPageNode>? nodes)
    {
        SchemaVersion = CurrentSchemaVersion;
        PageKey = NormalizeRequired(pageKey, nameof(pageKey));
        Title = NormalizeRequired(title, nameof(title));
        TenantId = tenantId;
        OwnerId = ownerId;
        AccessPolicy = accessPolicy ?? new PivotPageAccessPolicy();
        Parameters = NormalizeList(parameters);
        Nodes = (nodes ?? Array.Empty<PivotPageNode>()).ToArray();
    }

    /// <summary>Creates a page definition from server-owned tenant and owner values.</summary>
    public static PivotPageDefinition Create(
        string pageKey,
        string title,
        int tenantId,
        int ownerId,
        IEnumerable<string>? parameters,
        IEnumerable<PivotPageNode>? nodes,
        PivotPageAccessPolicy? accessPolicy = null) =>
        new(pageKey, title, tenantId, ownerId, accessPolicy, parameters, nodes);

    private static IReadOnlyList<string> NormalizeList(IEnumerable<string>? values) =>
        (values ?? Array.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static string NormalizeRequired(string value, string parameterName) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("A page value is required.", parameterName)
            : value.Trim();
}

/// <summary>Captures one page DSL validation error.</summary>
public sealed record PivotPageValidationError(string Code, string Path, string Message);

/// <summary>Contains deterministic validation results for a Pivot page definition.</summary>
public sealed record PivotPageValidationResult(IReadOnlyList<PivotPageValidationError> Errors)
{
    public bool IsValid => Errors.Count == 0;
}

/// <summary>Validates the safe Pivot page DSL before persistence, preview, or publication.</summary>
public static class PivotPageDefinitionValidator
{
    public const int MaxNodes = 100;
    public const int MaxDepth = 8;
    public const int MaxParameters = 32;
    public const int MaxAccessSubjects = 128;

    /// <summary>
    /// Validates tenant/owner binding, node shape, Function allow-list, and parameter sources.
    /// </summary>
    public static PivotPageValidationResult Validate(
        PivotPageDefinition? definition,
        int currentTenantId,
        int currentOwnerId,
        IEnumerable<string>? allowedFunctions,
        bool requireFunctionAllowList = true)
    {
        var errors = new List<PivotPageValidationError>();
        if (definition == null)
        {
            errors.Add(Error("page.required", "$", "A page definition is required."));
            return new(errors);
        }

        if (definition.SchemaVersion != PivotPageDefinition.CurrentSchemaVersion)
        {
            errors.Add(Error("page.schema.unsupported", "$.schemaVersion", "The page schema version is not supported."));
        }
        if (definition.TenantId != currentTenantId)
        {
            errors.Add(Error("page.tenant.mismatch", "$.tenantId", "The page tenant must match the current tenant."));
        }
        if (definition.OwnerId != currentOwnerId)
        {
            errors.Add(Error("page.owner.mismatch", "$.ownerId", "The page owner must match the current owner."));
        }
        if (definition.Parameters.Count > MaxParameters)
        {
            errors.Add(Error("page.parameters.limit", "$.parameters", "The page declares too many parameters."));
        }
        if (definition.AccessPolicy.RoleCodes.Count
                + definition.AccessPolicy.PermissionCodes.Count
                + definition.AccessPolicy.UserIds.Count
            > MaxAccessSubjects)
        {
            errors.Add(Error(
                "page.access.limit",
                "$.access",
                "The page access policy contains too many subjects."));
        }
        ValidateAccessCodes(
            definition.AccessPolicy.RoleCodes,
            "$.access.roleCodes",
            errors);
        ValidateAccessCodes(
            definition.AccessPolicy.PermissionCodes,
            "$.access.permissionCodes",
            errors);
        if (definition.AccessPolicy.UserIds.Any(value => value <= 0))
        {
            errors.Add(Error(
                "page.access.user.invalid",
                "$.access.userIds",
                "Page access user identifiers must be positive."));
        }

        var parameters = definition.Parameters.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var functions = (allowedFunctions ?? Array.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var nodeCount = 0;
        foreach (var node in definition.Nodes)
        {
            ValidateNode(
                node,
                "$.nodes",
                1,
                parameters,
                functions,
                requireFunctionAllowList,
                errors,
                ref nodeCount);
        }

        if (nodeCount > MaxNodes)
        {
            errors.Add(Error("page.nodes.limit", "$.nodes", "The page contains too many nodes."));
        }

        return new(errors);
    }

    /// <summary>
    /// Validates a published static page for tenant-scoped read-only rendering.
    /// Published static mode never executes Function nodes and therefore does not
    /// transfer the authoring owner into the viewer's authorization context.
    /// </summary>
    public static PivotPageValidationResult ValidatePublishedStatic(
        PivotPageDefinition? definition,
        int currentTenantId)
    {
        if (definition == null)
        {
            return Validate(null, currentTenantId, 0, Array.Empty<string>());
        }

        // Reuse the canonical validator while binding owner checks to the immutable
        // published provenance and using an empty Function allow-list.
        return Validate(definition, currentTenantId, definition.OwnerId, Array.Empty<string>());
    }

    /// <summary>
    /// Validates a published page for the authenticated runtime. Function
    /// identity and binding shape are checked, while authorization is evaluated
    /// immediately before each execution.
    /// </summary>
    public static PivotPageValidationResult ValidatePublishedRuntime(
        PivotPageDefinition? definition,
        int currentTenantId)
    {
        if (definition == null)
        {
            return Validate(null, currentTenantId, 0, Array.Empty<string>());
        }

        return Validate(
            definition,
            currentTenantId,
            definition.OwnerId,
            allowedFunctions: null,
            requireFunctionAllowList: false);
    }

    private static void ValidateNode(
        PivotPageNode? node,
        string path,
        int depth,
        IReadOnlySet<string> parameters,
        IReadOnlySet<string> functions,
        bool requireFunctionAllowList,
        ICollection<PivotPageValidationError> errors,
        ref int nodeCount)
    {
        nodeCount++;
        if (node == null)
        {
            errors.Add(Error("node.required", path, "A page node is required."));
            return;
        }
        if (depth > MaxDepth)
        {
            errors.Add(Error("node.depth.limit", path, "The page nesting depth is too large."));
            return;
        }

        switch (node.Type)
        {
            case PivotPageNodeType.Page:
            case PivotPageNodeType.Stack:
            case PivotPageNodeType.Grid:
            case PivotPageNodeType.Card:
                for (var index = 0; index < node.Children.Count; index++)
                {
                    ValidateNode(
                        node.Children[index],
                        $"{path}[{index}]",
                        depth + 1,
                        parameters,
                        functions,
                        requireFunctionAllowList,
                        errors,
                        ref nodeCount);
                }
                break;
            case PivotPageNodeType.Text:
                if (string.IsNullOrWhiteSpace(node.Text))
                {
                    errors.Add(Error("text.required", path, "A text node must contain text."));
                }
                if (node.Text?.Contains('<') == true || node.Text?.Contains('>') == true)
                {
                    errors.Add(Error("text.markup.denied", path, "Text nodes must not contain markup."));
                }
                break;
            case PivotPageNodeType.Function:
                ValidateFunctionNode(
                    node,
                    path,
                    parameters,
                    functions,
                    requireFunctionAllowList,
                    errors);
                break;
            case PivotPageNodeType.Table:
            case PivotPageNodeType.List:
            case PivotPageNodeType.Input:
            case PivotPageNodeType.Button:
            case PivotPageNodeType.Alert:
                ValidateComponentNode(node, path, errors);
                break;
            default:
                errors.Add(Error("node.type.denied", path, "The page node type is not allowed."));
                break;
        }
    }

    private static void ValidateComponentNode(
        PivotPageNode node,
        string path,
        ICollection<PivotPageValidationError> errors)
    {
        if (node.Children.Count > 0)
        {
            errors.Add(Error(
                "component.children.denied",
                $"{path}.children",
                "Only Card components may contain children."));
        }

        if (node.Properties.Count > 32)
        {
            errors.Add(Error(
                "component.properties.limit",
                $"{path}.properties",
                "A component contains too many properties."));
        }
        foreach (var property in node.Properties)
        {
            if (string.IsNullOrWhiteSpace(property.Key) || property.Key.Length > 80)
            {
                errors.Add(Error(
                    "component.property.invalid",
                    $"{path}.properties",
                    "Component property names must be non-empty and bounded."));
            }
            if (property.Value?.Length > 2_000)
            {
                errors.Add(Error(
                    "component.property.limit",
                    $"{path}.properties.{property.Key}",
                    "Component property values are too long."));
            }
        }

        if (node.Columns.Count > 32)
        {
            errors.Add(Error(
                "component.columns.limit",
                $"{path}.columns",
                "A table contains too many columns."));
        }
        foreach (var column in node.Columns)
        {
            if (string.IsNullOrWhiteSpace(column.Key) ||
                string.IsNullOrWhiteSpace(column.Label) ||
                column.Key.Length > 80 ||
                column.Label.Length > 200 ||
                column.Width is <= 0 or > 2_000)
            {
                errors.Add(Error(
                    "component.column.invalid",
                    $"{path}.columns",
                    "Table column metadata is invalid."));
            }
        }

        if (node.Type == PivotPageNodeType.Input &&
            (!node.Properties.TryGetValue("name", out var name) ||
             string.IsNullOrWhiteSpace(name)))
        {
            errors.Add(Error(
                "input.name.required",
                $"{path}.properties.name",
                "An Input component must declare a name."));
        }
        if (node.Type == PivotPageNodeType.Alert &&
            (!node.Properties.TryGetValue("message", out var message) ||
             string.IsNullOrWhiteSpace(message)))
        {
            errors.Add(Error(
                "alert.message.required",
                $"{path}.properties.message",
                "An Alert component must declare a message."));
        }
    }

    private static void ValidateFunctionNode(
        PivotPageNode node,
        string path,
        IReadOnlySet<string> parameters,
        IReadOnlySet<string> functions,
        bool requireFunctionAllowList,
        ICollection<PivotPageValidationError> errors)
    {
        var functionId = $"{node.ModuleUid}|{node.FunctionKey}";
        if (string.IsNullOrWhiteSpace(node.ModuleUid) || string.IsNullOrWhiteSpace(node.FunctionKey))
        {
            errors.Add(Error("function.identity.required", path, "A Function node must identify its module and Function."));
        }
        else if (requireFunctionAllowList && !functions.Contains(functionId))
        {
            errors.Add(Error("function.not.allowed", path, "The Function is not in the server-provided allow-list."));
        }
        if (!node.RequiredScope.HasFlag(PivotPageScope.Tenant))
        {
            errors.Add(Error("function.tenant.scope.required", path, "A Function node must declare tenant scope."));
        }
        if (node.RequiredScope.HasFlag(PivotPageScope.Object))
        {
            if (!node.Bindings.TryGetValue("objectId", out var objectBinding)
                || objectBinding.Source != PivotPageValueSource.PageParameter
                || !string.Equals(objectBinding.Value, "objectId", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add(Error(
                    "function.object.binding.required",
                    $"{path}.bindings.objectId",
                    "An Object-scoped Function must bind objectId from the declared objectId page parameter."));
            }
        }

        foreach (var binding in node.Bindings)
        {
            if (string.IsNullOrWhiteSpace(binding.Key) || binding.Value == null)
            {
                errors.Add(Error("binding.invalid", $"{path}.bindings", "Function bindings must have a name and value source."));
                continue;
            }
            if (binding.Value.Source == PivotPageValueSource.PageParameter &&
                (string.IsNullOrWhiteSpace(binding.Value.Value) ||
                 !parameters.Contains(binding.Value.Value)))
            {
                errors.Add(Error("binding.parameter.denied", $"{path}.bindings.{binding.Key}", "The page parameter is not declared."));
            }
        }
    }

    private static PivotPageValidationError Error(string code, string path, string message) =>
        new(code, path, message);

    private static void ValidateAccessCodes(
        IEnumerable<string> values,
        string path,
        ICollection<PivotPageValidationError> errors)
    {
        foreach (var value in values ?? Array.Empty<string>())
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > 200)
            {
                errors.Add(Error(
                    "page.access.code.invalid",
                    path,
                    "Page access role and permission codes must be bounded values."));
            }
        }
    }
}

/// <summary>Contains the result of parsing an untrusted page JSON document.</summary>
public sealed record PivotPageDefinitionParseResult(
    PivotPageDefinition? Definition,
    IReadOnlyList<PivotPageValidationError> Errors)
{
    public bool IsValid => Definition != null && Errors.Count == 0;
}

/// <summary>
/// Parses only the explicitly supported Pivot page DSL fields from untrusted JSON.
/// Tenant and owner values are always supplied by the server.
/// </summary>
public static class PivotPageDefinitionJsonCodec
{
    /// <summary>
    /// Parses a JSON page document and binds it to trusted server tenant/owner values.
    /// </summary>
    public static PivotPageDefinitionParseResult Parse(
        string json,
        int tenantId,
        int ownerId)
    {
        var errors = new List<PivotPageValidationError>();
        if (string.IsNullOrWhiteSpace(json))
        {
            errors.Add(Error("page.json.required", "$", "A page JSON document is required."));
            return new(null, errors);
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                errors.Add(Error("page.json.object", "$", "The page JSON root must be an object."));
                return new(null, errors);
            }

            var root = document.RootElement;
            var pageKey = ReadString(root, "pageKey");
            var title = ReadString(root, "title");
            var accessPolicy = ReadAccessPolicy(root, "$.access", errors);
            var parameters = ReadStringArray(root, "parameters", "$.parameters", errors);
            var nodes = ReadNodes(root, "nodes", "$.nodes", errors);

            ValidateClientScope(root, "tenantId", tenantId, "$.tenantId", errors);
            ValidateClientScope(root, "ownerId", ownerId, "$.ownerId", errors);

            if (pageKey == null)
            {
                errors.Add(Error("page.key.required", "$.pageKey", "A page key is required."));
            }
            if (title == null)
            {
                errors.Add(Error("page.title.required", "$.title", "A page title is required."));
            }
            if (errors.Count > 0)
            {
                return new(null, errors);
            }

            return new(
                PivotPageDefinition.Create(
                    pageKey,
                    title,
                    tenantId,
                    ownerId,
                    parameters,
                    nodes,
                    accessPolicy),
                errors);
        }
        catch (JsonException)
        {
            errors.Add(Error("page.json.invalid", "$", "The page JSON document is invalid."));
            return new(null, errors);
        }
        catch (ArgumentException exception)
        {
            errors.Add(Error("page.json.invalid", "$", exception.Message));
            return new(null, errors);
        }
    }

    private static IReadOnlyList<PivotPageNode> ReadNodes(
        JsonElement parent,
        string propertyName,
        string path,
        ICollection<PivotPageValidationError> errors)
    {
        if (!TryGetProperty(parent, propertyName, out var value))
        {
            return Array.Empty<PivotPageNode>();
        }
        if (value.ValueKind != JsonValueKind.Array)
        {
            errors.Add(Error("nodes.array.required", path, "Nodes must be an array."));
            return Array.Empty<PivotPageNode>();
        }

        var nodes = new List<PivotPageNode>();
        var index = 0;
        foreach (var item in value.EnumerateArray())
        {
            var node = ReadNode(item, $"{path}[{index}]", errors);
            if (node != null)
            {
                nodes.Add(node);
            }
            index++;
        }
        return nodes;
    }

    private static PivotPageNode? ReadNode(
        JsonElement value,
        string path,
        ICollection<PivotPageValidationError> errors)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            errors.Add(Error("node.object.required", path, "Each node must be an object."));
            return null;
        }

        var id = ReadString(value, "id");
        var typeText = ReadString(value, "type");
        if (id == null)
        {
            errors.Add(Error("node.id.required", $"{path}.id", "A node id is required."));
            return null;
        }
        if (!Enum.TryParse<PivotPageNodeType>(typeText, true, out var type))
        {
            errors.Add(Error("node.type.denied", $"{path}.type", "The node type is not supported."));
            return null;
        }

        try
        {
            if (type is PivotPageNodeType.Page
                or PivotPageNodeType.Stack
                or PivotPageNodeType.Grid)
            {
                return PivotPageNode.Container(
                    id,
                    type,
                    ReadNodes(value, "children", $"{path}.children", errors));
            }

            if (type == PivotPageNodeType.Card)
            {
                return PivotPageNode.ComponentNode(
                    id,
                    type,
                    ReadProperties(value, "properties", $"{path}.properties", errors),
                    columns: null,
                    children: ReadNodes(value, "children", $"{path}.children", errors));
            }

            if (type == PivotPageNodeType.Text)
            {
                var text = ReadString(value, "text");
                if (text == null)
                {
                    errors.Add(Error("text.required", $"{path}.text", "A text value is required."));
                    return null;
                }
                return PivotPageNode.TextNode(id, text);
            }

            if (type != PivotPageNodeType.Function)
            {
                return PivotPageNode.ComponentNode(
                    id,
                    type,
                    ReadProperties(value, "properties", $"{path}.properties", errors),
                    ReadColumns(value, "columns", $"{path}.columns", errors));
            }

            var moduleUid = ReadString(value, "moduleUid");
            var functionKey = ReadString(value, "functionKey");
            var scope = ReadScope(value, "requiredScope", $"{path}.requiredScope", errors);
            var bindings = ReadBindings(value, "bindings", $"{path}.bindings", errors);
            return PivotPageNode.FunctionNode(id, moduleUid, functionKey, scope, bindings);
        }
        catch (ArgumentException exception)
        {
            errors.Add(Error("node.invalid", path, exception.Message));
            return null;
        }
    }

    private static IReadOnlyDictionary<string, string> ReadProperties(
        JsonElement parent,
        string propertyName,
        string path,
        ICollection<PivotPageValidationError> errors)
    {
        if (!TryGetProperty(parent, propertyName, out var value))
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
        if (value.ValueKind != JsonValueKind.Object)
        {
            errors.Add(Error("properties.object.required", path, "Component properties must be an object."));
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        var properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in value.EnumerateObject())
        {
            if (property.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
            {
                errors.Add(Error(
                    "property.value.invalid",
                    $"{path}.{property.Name}",
                    "Component property values must be JSON scalar values."));
                continue;
            }
            var rawValue = ReadRawValue(value, property.Name);
            if (rawValue == null)
            {
                errors.Add(Error(
                    "property.value.invalid",
                    $"{path}.{property.Name}",
                    "Component property values must be JSON scalar values."));
                continue;
            }
            properties[property.Name] = rawValue;
        }
        return properties;
    }

    private static IReadOnlyList<PivotPageColumn> ReadColumns(
        JsonElement parent,
        string propertyName,
        string path,
        ICollection<PivotPageValidationError> errors)
    {
        if (!TryGetProperty(parent, propertyName, out var value))
        {
            return Array.Empty<PivotPageColumn>();
        }
        if (value.ValueKind != JsonValueKind.Array)
        {
            errors.Add(Error("columns.array.required", path, "Table columns must be an array."));
            return Array.Empty<PivotPageColumn>();
        }

        var columns = new List<PivotPageColumn>();
        var index = 0;
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                errors.Add(Error(
                    "column.object.required",
                    $"{path}[{index}]",
                    "Each table column must be an object."));
                index++;
                continue;
            }

            var key = ReadString(item, "key");
            var label = ReadString(item, "label");
            int? width = null;
            if (TryGetProperty(item, "width", out var widthValue))
            {
                if (widthValue.ValueKind != JsonValueKind.Number ||
                    !widthValue.TryGetInt32(out var parsedWidth))
                {
                    errors.Add(Error(
                        "column.width.invalid",
                        $"{path}[{index}].width",
                        "A table column width must be an integer."));
                }
                else
                {
                    width = parsedWidth;
                }
            }

            var sortable = TryGetProperty(item, "sortable", out var sortableValue) &&
                sortableValue.ValueKind == JsonValueKind.True;
            if (key == null || label == null)
            {
                errors.Add(Error(
                    "column.identity.required",
                    $"{path}[{index}]",
                    "A table column requires a key and label."));
            }
            else
            {
                columns.Add(new PivotPageColumn(key, label, width, sortable));
            }
            index++;
        }
        return columns;
    }

    private static IReadOnlyDictionary<string, PivotPageValueBinding> ReadBindings(
        JsonElement parent,
        string propertyName,
        string path,
        ICollection<PivotPageValidationError> errors)
    {
        if (!TryGetProperty(parent, propertyName, out var value))
        {
            return new Dictionary<string, PivotPageValueBinding>(StringComparer.OrdinalIgnoreCase);
        }
        if (value.ValueKind != JsonValueKind.Object)
        {
            errors.Add(Error("binding.object.required", path, "Bindings must be an object."));
            return new Dictionary<string, PivotPageValueBinding>(StringComparer.OrdinalIgnoreCase);
        }

        var bindings = new Dictionary<string, PivotPageValueBinding>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in value.EnumerateObject())
        {
            if (property.Value.ValueKind != JsonValueKind.Object)
            {
                errors.Add(Error("binding.object.required", $"{path}.{property.Name}", "A binding must be an object."));
                continue;
            }
            var sourceText = ReadString(property.Value, "source");
            if (!Enum.TryParse<PivotPageValueSource>(sourceText, true, out var source))
            {
                errors.Add(Error("binding.source.denied", $"{path}.{property.Name}.source", "The binding source is not supported."));
                continue;
            }

            var rawValue = ReadRawValue(property.Value, "value");
            bindings[property.Name] = source switch
            {
                PivotPageValueSource.Literal => PivotPageValueBinding.Literal(rawValue ?? string.Empty),
                PivotPageValueSource.CurrentTenantId => PivotPageValueBinding.CurrentTenantId(),
                PivotPageValueSource.CurrentOwnerId => PivotPageValueBinding.CurrentOwnerId(),
                PivotPageValueSource.CurrentUserId => PivotPageValueBinding.CurrentUserId(),
                PivotPageValueSource.PageParameter => PivotPageValueBinding.PageParameter(rawValue ?? string.Empty),
                _ => PivotPageValueBinding.Literal(string.Empty)
            };
        }
        return bindings;
    }

    private static PivotPageScope ReadScope(
        JsonElement parent,
        string propertyName,
        string path,
        ICollection<PivotPageValidationError> errors)
    {
        if (!TryGetProperty(parent, propertyName, out var value))
        {
            return PivotPageScope.None;
        }
        if (value.ValueKind == JsonValueKind.String)
        {
            return ParseScopeText(value.GetString(), path, errors);
        }
        if (value.ValueKind != JsonValueKind.Array)
        {
            errors.Add(Error("scope.invalid", path, "Required scope must be a string or array."));
            return PivotPageScope.None;
        }

        var scope = PivotPageScope.None;
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String)
            {
                errors.Add(Error("scope.invalid", path, "Scope values must be strings."));
                continue;
            }
            scope |= ParseScopeText(item.GetString(), path, errors);
        }
        return scope;
    }

    private static PivotPageScope ParseScopeText(
        string? text,
        string path,
        ICollection<PivotPageValidationError> errors)
    {
        var scope = PivotPageScope.None;
        foreach (var token in (text ?? string.Empty)
                     .Split(new[] { ',', '|', ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (Enum.TryParse<PivotPageScope>(token, true, out var parsed))
            {
                scope |= parsed;
            }
            else
            {
                errors.Add(Error("scope.denied", path, "The scope value is not supported."));
            }
        }
        return scope;
    }

    private static IReadOnlyList<string> ReadStringArray(
        JsonElement parent,
        string propertyName,
        string path,
        ICollection<PivotPageValidationError> errors)
    {
        if (!TryGetProperty(parent, propertyName, out var value))
        {
            return Array.Empty<string>();
        }
        if (value.ValueKind != JsonValueKind.Array)
        {
            errors.Add(Error("parameters.array.required", path, "Parameters must be an array."));
            return Array.Empty<string>();
        }
        var values = new List<string>();
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(item.GetString()))
            {
                errors.Add(Error("parameters.string.required", path, "Parameters must contain non-empty strings."));
                continue;
            }
            values.Add(item.GetString()!.Trim());
        }
        return values;
    }

    private static PivotPageAccessPolicy ReadAccessPolicy(
        JsonElement parent,
        string path,
        ICollection<PivotPageValidationError> errors)
    {
        if (!TryGetProperty(parent, "access", out var value))
        {
            return new PivotPageAccessPolicy();
        }
        if (value.ValueKind != JsonValueKind.Object)
        {
            errors.Add(Error(
                "page.access.object.required",
                path,
                "Page access policy must be an object."));
            return new PivotPageAccessPolicy();
        }

        var roleCodes = ReadStringArray(
            value,
            "roleCodes",
            $"{path}.roleCodes",
            errors);
        var permissionCodes = ReadStringArray(
            value,
            "permissionCodes",
            $"{path}.permissionCodes",
            errors);
        var userIds = new List<int>();
        if (TryGetProperty(value, "userIds", out var users))
        {
            if (users.ValueKind != JsonValueKind.Array)
            {
                errors.Add(Error(
                    "page.access.users.array.required",
                    $"{path}.userIds",
                    "Page access user identifiers must be an array."));
            }
            else
            {
                foreach (var user in users.EnumerateArray())
                {
                    if (user.ValueKind != JsonValueKind.Number
                        || !user.TryGetInt32(out var userId)
                        || userId <= 0)
                    {
                        errors.Add(Error(
                            "page.access.user.invalid",
                            $"{path}.userIds",
                            "Page access user identifiers must be positive integers."));
                        continue;
                    }
                    userIds.Add(userId);
                }
            }
        }

        return PivotPageAccessPolicy.Create(roleCodes, permissionCodes, userIds);
    }

    private static string? ReadString(JsonElement parent, string propertyName) =>
        TryGetProperty(parent, propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? (string.IsNullOrWhiteSpace(value.GetString()) ? null : value.GetString()!.Trim())
            : null;

    private static string? ReadRawValue(JsonElement parent, string propertyName) =>
        TryGetProperty(parent, propertyName, out var value)
            ? value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetRawText()
            : null;

    private static void ValidateClientScope(
        JsonElement parent,
        string propertyName,
        int serverValue,
        string path,
        ICollection<PivotPageValidationError> errors)
    {
        if (!TryGetProperty(parent, propertyName, out var value))
        {
            return;
        }
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var clientValue) ||
            clientValue != serverValue)
        {
            errors.Add(Error("page.scope.mismatch", path, "Client scope values must match the server context."));
        }
    }

    private static bool TryGetProperty(JsonElement parent, string name, out JsonElement value)
    {
        foreach (var property in parent.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }
        value = default;
        return false;
    }

    private static PivotPageValidationError Error(string code, string path, string message) =>
        new(code, path, message);
}
