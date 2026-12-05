/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WorkspaceAgentHost.cs
    File description: cross-platform Workspace Agent host based on NDJSON/stdin/stdout

    Created by: Senparc - 20261024

    Modified by: Senparc - 20261103
    Change description: v0.2.1 implement connection manager and workspace file system provider

    Modified by: Senparc - 20261111
    Change description: v0.2.2 Updated module behavior and related support.

    Modified by: Senparc - 20261111
    Change description: retain Workspace Agent operation failure diagnostics and write them to standard error

    Modified by: Senparc - 20261112
    Change description: v0.2.3 support path globs and content regex search, and improve error diagnostics

    Modified by: Senparc - 20261119
    Change description: v0.2.4 Improved Workspace Agent runtime diagnostics and packaging

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261205
    Change description: v1.1.0-preview.3 Increase the default Workspace complete-file read limit to 10 MiB

    Modified by: Senparc - 20261206
    Change description: v1.1.0-preview.3 chore: update package versions and release notes across multiple projects

----------------------------------------------------------------*/

using System.Text.Json;
using Senparc.Xncf.Workspace.Abstractions;

namespace Senparc.Xncf.WorkspaceAgent;

public static class WorkspaceAgentHost
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Runs the NDJSON Workspace Agent host loop, parsing requests from stdin,
    /// dispatching operations, and writing one response per input line.
    /// </summary>
    /// <param name="args">Command-line options such as <c>--root</c> and quota settings.</param>
    /// <param name="input">The NDJSON request reader.</param>
    /// <param name="output">The NDJSON response writer.</param>
    /// <param name="error">The diagnostic error writer.</param>
    /// <param name="cancellationToken">Token used to stop the host loop.</param>
    /// <returns>Process exit code: 0 for normal operation, 2 for invalid options, 3 for startup failure.</returns>
    public static async Task<int> RunAsync(
        string[] args,
        TextReader input,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken)
    {
        WorkspaceAgentOptions options;
        try
        {
            options = ParseOptions(args);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
            return 2;
        }

        WorkspaceFileSystemEngine engine;
        try
        {
            engine = new WorkspaceFileSystemEngine(options);
        }
        catch (Exception exception)
        {
            await error.WriteLineAsync($"Workspace Agent could not start: {exception.Message}").ConfigureAwait(false);
            return 3;
        }

        while (!cancellationToken.IsCancellationRequested)
        {
            var line = await input.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line == null)
            {
                break;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            WorkspaceAgentRequest? request = null;
            WorkspaceAgentResponse response;
            try
            {
                request = JsonSerializer.Deserialize<WorkspaceAgentRequest>(line, JsonOptions)
                    ?? throw new JsonException("Workspace Agent request is empty.");
                response = await ExecuteAsync(engine, options, request, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                await error.WriteLineAsync(
                    $"Workspace Agent request failed: Operation={request?.Operation ?? "(invalid)"}; " +
                    $"Error={exception.GetType().FullName}: {exception.Message}")
                    .ConfigureAwait(false);
                response = CreateErrorResponse(request?.Id ?? string.Empty, exception);
            }

            await output.WriteLineAsync(JsonSerializer.Serialize(response, JsonOptions)).ConfigureAwait(false);
            await output.FlushAsync(cancellationToken).ConfigureAwait(false);
            if (request?.Operation == WorkspaceAgentOperations.Shutdown)
            {
                break;
            }
        }

        return 0;
    }

    /// <summary>
    /// Dispatches one parsed agent request to the corresponding file-system engine operation.
    /// </summary>
    /// <param name="engine">The workspace file-system engine.</param>
    /// <param name="options">The host execution options.</param>
    /// <param name="request">The parsed request.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task containing the serialized-success response.</returns>
    /// <exception cref="ArgumentException">Thrown when the operation is unsupported.</exception>
    private static async Task<WorkspaceAgentResponse> ExecuteAsync(
        WorkspaceFileSystemEngine engine,
        WorkspaceAgentOptions options,
        WorkspaceAgentRequest request,
        CancellationToken cancellationToken)
    {
        object? result = request.Operation switch
        {
            WorkspaceAgentOperations.Ping => new WorkspaceAgentRuntimeInfo(
                Environment.ProcessId,
                Environment.OSVersion.Platform.ToString(),
                engine.RootPath,
                options.ExecutionEnabled,
                options.IsolationLevel),
            WorkspaceAgentOperations.List => await engine.ListAsync(
                Deserialize<WorkspaceAgentListRequest>(request).RelativePath,
                cancellationToken).ConfigureAwait(false),
            WorkspaceAgentOperations.Stat => await engine.GetFileInfoAsync(
                Deserialize<WorkspaceAgentPathRequest>(request).RelativePath,
                cancellationToken).ConfigureAwait(false),
            WorkspaceAgentOperations.Read => await ReadAsync(engine, request, cancellationToken).ConfigureAwait(false),
            WorkspaceAgentOperations.ReadTextWindow => await engine.ReadTextWindowAsync(
                Deserialize<WorkspaceTextWindowRequest>(request),
                cancellationToken).ConfigureAwait(false),
            WorkspaceAgentOperations.Write => await engine.WriteFileAsync(
                Deserialize<WorkspaceWriteFileRequest>(request),
                cancellationToken).ConfigureAwait(false),
            WorkspaceAgentOperations.CreateDirectory => await CreateDirectoryAsync(
                engine,
                request,
                cancellationToken).ConfigureAwait(false),
            WorkspaceAgentOperations.Delete => await DeleteAsync(
                engine,
                request,
                cancellationToken).ConfigureAwait(false),
            WorkspaceAgentOperations.Move => await MoveAsync(
                engine,
                request,
                cancellationToken).ConfigureAwait(false),
            WorkspaceAgentOperations.Copy => await CopyAsync(
                engine,
                request,
                cancellationToken).ConfigureAwait(false),
            WorkspaceAgentOperations.Search => await engine.SearchAsync(
                Deserialize<WorkspaceSearchRequest>(request),
                cancellationToken).ConfigureAwait(false),
            WorkspaceAgentOperations.Patch => await engine.ApplyPatchAsync(
                Deserialize<WorkspacePatchRequest>(request),
                cancellationToken).ConfigureAwait(false),
            WorkspaceAgentOperations.ExecuteCommand => await engine.ExecuteCommandAsync(
                Deserialize<WorkspaceCommandRequest>(request),
                cancellationToken).ConfigureAwait(false),
            WorkspaceAgentOperations.ExecutePython => await engine.ExecutePythonAsync(
                Deserialize<WorkspacePythonRequest>(request),
                cancellationToken).ConfigureAwait(false),
            WorkspaceAgentOperations.Shutdown => new { stopped = true },
            _ => throw new ArgumentException("Unsupported Workspace Agent operation.")
        };

        return new WorkspaceAgentResponse(
            request.Id,
            true,
            JsonSerializer.SerializeToElement(result, JsonOptions));
    }

    /// <summary>Executes a bounded file read request.</summary>
    /// <param name="engine">The workspace engine.</param><param name="request">The agent request.</param><param name="cancellationToken">Cancellation token.</param>
    private static async Task<object?> ReadAsync(
        WorkspaceFileSystemEngine engine,
        WorkspaceAgentRequest request,
        CancellationToken cancellationToken)
    {
        var payload = Deserialize<WorkspaceAgentReadRequest>(request);
        return await engine.ReadFileAsync(
            payload.RelativePath,
            payload.MaxBytes,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Creates a workspace-relative directory.</summary>
    /// <param name="engine">The workspace engine.</param><param name="request">The agent request.</param><param name="cancellationToken">Cancellation token.</param>
    private static async Task<object?> CreateDirectoryAsync(
        WorkspaceFileSystemEngine engine,
        WorkspaceAgentRequest request,
        CancellationToken cancellationToken)
    {
        await engine.CreateDirectoryAsync(
            Deserialize<WorkspaceAgentPathRequest>(request).RelativePath,
            cancellationToken).ConfigureAwait(false);
        return null;
    }

    /// <summary>Deletes a workspace entry using the request's recursive/ETag policy.</summary>
    /// <param name="engine">The workspace engine.</param><param name="request">The agent request.</param><param name="cancellationToken">Cancellation token.</param>
    private static async Task<object?> DeleteAsync(
        WorkspaceFileSystemEngine engine,
        WorkspaceAgentRequest request,
        CancellationToken cancellationToken)
    {
        await engine.DeleteEntryAsync(
            Deserialize<WorkspaceDeleteEntryRequest>(request),
            cancellationToken).ConfigureAwait(false);
        return null;
    }

    /// <summary>Moves a workspace entry using the request's overwrite/ETag policy.</summary>
    /// <param name="engine">The workspace engine.</param><param name="request">The agent request.</param><param name="cancellationToken">Cancellation token.</param>
    private static async Task<object?> MoveAsync(
        WorkspaceFileSystemEngine engine,
        WorkspaceAgentRequest request,
        CancellationToken cancellationToken)
    {
        await engine.MoveEntryAsync(
            Deserialize<WorkspaceMoveEntryRequest>(request),
            cancellationToken).ConfigureAwait(false);
        return null;
    }

    /// <summary>Copies a workspace entry using the request's overwrite/ETag policy.</summary>
    /// <param name="engine">The workspace engine.</param><param name="request">The agent request.</param><param name="cancellationToken">Cancellation token.</param>
    private static async Task<object?> CopyAsync(
        WorkspaceFileSystemEngine engine,
        WorkspaceAgentRequest request,
        CancellationToken cancellationToken)
    {
        await engine.CopyEntryAsync(
            Deserialize<WorkspaceCopyEntryRequest>(request),
            cancellationToken).ConfigureAwait(false);
        return null;
    }

    private static T Deserialize<T>(WorkspaceAgentRequest request)
    {
        return request.Payload.Deserialize<T>(JsonOptions)
               ?? throw new JsonException($"Workspace Agent payload for {request.Operation} is invalid.");
    }

    /// <summary>
    /// Maps an exception to a stable Workspace Agent error code and response.
    /// </summary>
    /// <param name="requestId">The failed request identifier.</param>
    /// <param name="exception">The operation exception.</param>
    /// <returns>A failed response.</returns>
    private static WorkspaceAgentResponse CreateErrorResponse(string requestId, Exception exception)
    {
        var (code, message) = exception switch
        {
            WorkspaceLimitException => ("limit", exception.Message),
            WorkspaceConflictException => ("conflict", exception.Message),
            UnauthorizedAccessException => ("forbidden", exception.Message),
            FileNotFoundException or DirectoryNotFoundException => ("not-found", exception.Message),
            ArgumentException or JsonException => ("invalid-request", exception.Message),
            IOException => ("io-error", exception.Message),
            OperationCanceledException => ("cancelled", "Workspace operation was cancelled."),
            _ => ("internal-error", exception.Message)
        };
        return new WorkspaceAgentResponse(
            requestId,
            false,
            Error: new WorkspaceAgentError(code, message));
    }

    /// <summary>
    /// Parses and validates Workspace Agent command-line options.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The configured agent options.</returns>
    /// <exception cref="ArgumentException">Thrown when an argument is malformed or root is missing.</exception>
    private static WorkspaceAgentOptions ParseOptions(string[] args)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < args.Length; index++)
        {
            var argument = args[index];
            if (!argument.StartsWith("--", StringComparison.Ordinal) || index + 1 >= args.Length)
            {
                throw new ArgumentException($"Invalid Workspace Agent argument: {argument}");
            }

            values[argument[2..]] = args[++index];
        }

        if (!values.TryGetValue("root", out var root) || string.IsNullOrWhiteSpace(root))
        {
            throw new ArgumentException("Workspace Agent requires --root.");
        }

        return new WorkspaceAgentOptions(
            root,
            GetLong(values, "max-workspace-bytes", 2L * 1024 * 1024 * 1024),
            GetInt(values, "max-entries", 5000),
            GetInt(values, "max-read-bytes", WorkspaceLimits.DefaultMaxFileReadBytes),
            GetInt(values, "max-write-bytes", 10 * 1024 * 1024),
            GetInt(values, "max-search-file-bytes", 4 * 1024 * 1024),
            GetInt(values, "max-search-files", 10_000),
            GetInt(values, "max-search-results", 200),
            GetInt(values, "command-timeout-seconds", 60),
            GetInt(values, "max-command-output-bytes", 2 * 1024 * 1024),
            GetBool(values, "execution-enabled", false),
            values.GetValueOrDefault("isolation-level", "NativeFileAccess"),
            values.GetValueOrDefault("allowed-commands", string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    /// <summary>Reads an integer option with a fallback.</summary>
    /// <param name="values">The parsed option map.</param><param name="key">The option name.</param><param name="fallback">The fallback value.</param>
    private static int GetInt(IReadOnlyDictionary<string, string> values, string key, int fallback)
    {
        return values.TryGetValue(key, out var value) && int.TryParse(value, out var parsed)
            ? parsed
            : fallback;
    }

    /// <summary>Reads a long option with a fallback.</summary>
    /// <param name="values">The parsed option map.</param><param name="key">The option name.</param><param name="fallback">The fallback value.</param>
    private static long GetLong(IReadOnlyDictionary<string, string> values, string key, long fallback)
    {
        return values.TryGetValue(key, out var value) && long.TryParse(value, out var parsed)
            ? parsed
            : fallback;
    }

    /// <summary>Reads a Boolean option with a fallback.</summary>
    /// <param name="values">The parsed option map.</param><param name="key">The option name.</param><param name="fallback">The fallback value.</param>
    private static bool GetBool(IReadOnlyDictionary<string, string> values, string key, bool fallback)
    {
        return values.TryGetValue(key, out var value) && bool.TryParse(value, out var parsed)
            ? parsed
            : fallback;
    }
}
