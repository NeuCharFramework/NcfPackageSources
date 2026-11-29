/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningRuntimeSettings.cs
    File description: Related implementation.

    Created by: Senparc - 20261106

    Modified by: Senparc - 20261119
    Change description: v0.17.4 Localized AI fine-tuning and monitoring surfaces

    Modified by: Senparc - 20261127
    Change description: v0.17.4.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 fix: revert Senparc.AI version to 0.27.4 and enhance JSON action extraction

----------------------------------------------------------------*/

#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Senparc.Xncf.AIKernel.Domain.Models.FineTuning;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Persists Enabled and extra allowlist hosts under App_Data and applies them to the live options object.
/// Environment WorkerApiKeys stay an override. A missing settings file leaves the startup environment unchanged.
/// </summary>
public sealed class FineTuningRuntimeSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly FineTuningWorkerOptions _options;
    private readonly FineTuningSecretStore _secrets;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<FineTuningRuntimeSettings> _logger;
    private readonly string[] _environmentHosts;
    private readonly bool _environmentEnabled;
    private readonly string _path;
    private readonly object _gate = new();

    /// <summary>
    /// Initializes persisted runtime settings over the infrastructure options and secret store.
    /// </summary>
    /// <param name="options">Fine-tuning infrastructure options.</param>
    /// <param name="secrets">Worker secret store.</param>
    /// <param name="environment">Host environment used to locate runtime settings.</param>
    /// <param name="logger">Settings logger.</param>
    public FineTuningRuntimeSettings(IOptions<FineTuningWorkerOptions> options, FineTuningSecretStore secrets,
        IHostEnvironment environment, ILogger<FineTuningRuntimeSettings> logger)
    {
        _options = options.Value;
        _secrets = secrets;
        _environment = environment;
        _logger = logger;
        _environmentHosts = _options.AllowedHosts ?? [];
        _environmentEnabled = _options.Enabled;
        _path = Path.Combine(_environment.ContentRootPath, "App_Data", "Senparc.Xncf.AIKernel", "fine-tuning", "runtime.json");
    }

    /// <summary>
    /// Loads persisted enablement and allowlisted hosts into the live options object.
    /// </summary>
    public void ApplyStartup()
    {
        lock (_gate)
        {
            if (!File.Exists(_path))
            {
                Debug.WriteLine("[AIKernel] Fine-tuning runtime settings file is absent; startup environment remains in effect.");
                return;
            }

            var state = Read();
            Apply(state);
            _logger.LogInformation("Applied fine-tuning runtime settings from {Path}. Enabled={Enabled}.", _path, _options.Enabled);
            Debug.WriteLine($"[AIKernel] Applied fine-tuning runtime settings. Enabled={_options.Enabled}.");
        }
    }

    /// <summary>
    /// Persists and applies local fine-tuning enablement.
    /// </summary>
    /// <param name="enabled">Whether local fine-tuning should be enabled.</param>
    /// <returns>The resulting runtime status.</returns>
    public FineTuningRuntimeStatus SetEnabled(bool enabled)
    {
        lock (_gate)
        {
            var state = Current();
            state.Enabled = enabled;
            Write(state);
            Apply(state);
            _logger.LogInformation("Fine-tuning runtime enabled={Enabled}. Settings={Path}.", enabled, _path);
            Debug.WriteLine($"[AIKernel] Fine-tuning runtime enabled={enabled}. Settings={_path}.");
            return StatusUnlocked();
        }
    }

    /// <summary>
    /// Adds a non-loopback host to the persisted runtime allowlist.
    /// </summary>
    /// <param name="host">The host name to allow.</param>
    public void AllowHost(string host)
    {
        if (string.IsNullOrWhiteSpace(host) || FineTuningWorkerOptions.IsLoopbackHost(host))
            return;
        lock (_gate)
        {
            var state = Current();
            if (state.AllowedHosts.Contains(host, StringComparer.OrdinalIgnoreCase)
                || _environmentHosts.Contains(host, StringComparer.OrdinalIgnoreCase))
                return;
            state.AllowedHosts.Add(host);
            Write(state);
            Apply(state);
            _logger.LogInformation("Allowed fine-tuning worker host {Host}.", host);
            Debug.WriteLine($"[AIKernel] Allowed fine-tuning worker host {host}.");
        }
    }

    /// <summary>
    /// Gets the current effective runtime settings and discovered worker paths.
    /// </summary>
    /// <returns>The runtime status.</returns>
    public FineTuningRuntimeStatus GetStatus()
    {
        lock (_gate)
            return StatusUnlocked();
    }

    /// <summary>
    /// Creates a runtime status snapshot while the caller holds the settings lock.
    /// </summary>
    /// <returns>The current fine-tuning runtime status.</returns>
    private FineTuningRuntimeStatus StatusUnlocked() => new()
    {
        Enabled = _options.Enabled,
        SecretDirectory = _secrets.DirectoryPath,
        SettingsPath = _path,
        AllowedHosts = (_options.AllowedHosts ?? []).ToArray(),
        DiscoveredWorkerProject = FineTuningWorkerLaunch.DiscoverProject(_environment.ContentRootPath),
        DefaultDataRoot = FineTuningWorkerLaunch.DefaultDataRoot(_environment.ContentRootPath, "{alias}")
    };

    /// <summary>
    /// Loads current persisted runtime state or creates state from environment defaults.
    /// </summary>
    /// <returns>The current runtime state.</returns>
    private RuntimeState Current() => File.Exists(_path) ? Read() : new RuntimeState
    {
        Enabled = _environmentEnabled,
        AllowedHosts = []
    };

    /// <summary>
    /// Reads runtime settings from disk, falling back to environment defaults on read/JSON errors.
    /// </summary>
    /// <returns>The loaded or fallback runtime state.</returns>
    private RuntimeState Read()
    {
        try
        {
            var state = JsonSerializer.Deserialize<RuntimeState>(File.ReadAllText(_path), JsonOptions) ?? new RuntimeState();
            state.AllowedHosts ??= [];
            return state;
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            _logger.LogWarning(exception, "Fine-tuning runtime settings at {Path} could not be read.", _path);
            return new RuntimeState { Enabled = _environmentEnabled, AllowedHosts = [] };
        }
    }

    /// <summary>
    /// Persists a normalized runtime state atomically.
    /// </summary>
    /// <param name="state">The state to persist.</param>
    private void Write(RuntimeState state)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var persisted = new RuntimeState
        {
            Enabled = state.Enabled,
            AllowedHosts = state.AllowedHosts
                .Where(host => !string.IsNullOrWhiteSpace(host)
                    && !_environmentHosts.Contains(host, StringComparer.OrdinalIgnoreCase)
                    && !FineTuningWorkerOptions.IsLoopbackHost(host))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList()
        };
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(persisted, JsonOptions));
        File.Move(temporary, _path, overwrite: true);
    }

    /// <summary>
    /// Applies persisted enablement and allowlisted hosts to live options.
    /// </summary>
    /// <param name="state">The normalized runtime state.</param>
    private void Apply(RuntimeState state)
    {
        _options.Enabled = state.Enabled;
        _options.AllowedHosts = _environmentHosts
            .Concat(state.AllowedHosts ?? [])
            .Where(host => !string.IsNullOrWhiteSpace(host))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private sealed class RuntimeState
    {
        public bool Enabled { get; set; }
        public List<string> AllowedHosts { get; set; } = [];
    }
}
