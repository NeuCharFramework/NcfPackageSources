/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: ISandboxRuntime.cs
    File description: Related implementation.

    Created by: Senparc - 20260808

    Modified by: Senparc - 20260817
    Change description: v0.2.0 enhance the jupyter-csharp template and sandbox session management

    Modified by: Senparc - 20260822
    Change description: v0.2.0 enhance sandbox preview, Jupyter workspace, and session lifecycle management

    Modified by: Senparc - 20261119
    Change description: v0.4.4 Localized sandbox setup and runtime surfaces

    Modified by: Senparc - 20261127
    Change description: v0.4.4.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/
using Senparc.Xncf.Sandbox.Abstractions;

namespace Senparc.Xncf.Sandbox.Domain.Services.Runtime;

/// <summary>
/// Defines the runtime-provider contract used by Sandbox orchestration.
/// Implementations create, execute, inspect, and destroy isolated runtime sessions.
/// </summary>
public interface ISandboxRuntime
{
    SandboxRuntimeKind Kind { get; }

    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);

    Task<SandboxCreateRuntimeResult> CreateInteractiveAsync(
        SandboxCreateRuntimeRequest request,
        CancellationToken cancellationToken = default);

    Task<SandboxExecResult> ExecAsync(
        SandboxExecRequest request,
        CancellationToken cancellationToken = default);

    Task<SandboxExecResult> ExecInteractiveAsync(
        SandboxInteractiveExecRequest request,
        CancellationToken cancellationToken = default);

    Task DestroyAsync(string runtimeHandle, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> ListOrphanHandlesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> ListRunningHandlesAsync(CancellationToken cancellationToken = default);
}
