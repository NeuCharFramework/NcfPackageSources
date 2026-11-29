/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FunctionRenderSchemaAIFunction.cs
    File description: Related implementation.

    Created by: Senparc - 20260918

    Modified by: Senparc - 20260917
    Change description: v0.18.0 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.19.4 Localized agent management and task surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.0.0 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Add admin chat-tool task orchestration and MCP-aware chat improvements.

----------------------------------------------------------------*/

using Microsoft.Extensions.AI;
using Senparc.Ncf.XncfBase;
using Senparc.Ncf.XncfBase.FunctionRenders;
using System.Collections.Generic;
using System.Text.Json;

namespace Senparc.Xncf.AgentsManager.Domain.Services;

/// <summary>
/// Preserves the standard FunctionRender invocation while enriching its AI schema.
/// </summary>
internal sealed class FunctionRenderSchemaAIFunction : DelegatingAIFunction
{
    private readonly JsonElement _jsonSchema;

    /// <summary>
    /// Initializes a wrapper that augments a FunctionRender schema with selection metadata.
    /// </summary>
    /// <param name="innerFunction">The original FunctionRender AI function.</param>
    /// <param name="parameterInfos">The parameter metadata used to enrich the schema.</param>
    public FunctionRenderSchemaAIFunction(
        AIFunction innerFunction,
        IReadOnlyList<FunctionParameterInfo> parameterInfos)
        : base(innerFunction)
    {
        _jsonSchema = FunctionRenderAiSchemaBuilder.ApplySelectionMetadata(
            innerFunction.JsonSchema,
            parameterInfos);
    }

    /// <inheritdoc/>
    public override JsonElement JsonSchema => _jsonSchema;
}
