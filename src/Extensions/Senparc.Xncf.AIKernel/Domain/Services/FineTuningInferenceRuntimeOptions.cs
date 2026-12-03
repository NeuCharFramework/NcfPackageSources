/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningInferenceRuntimeOptions.cs
    File description: Configured independent inference runtime profiles

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Defines inference runtime profiles without storing raw secrets in Model Proposals.
/// </summary>
public sealed class FineTuningInferenceRuntimeOptions
{
    public const string SectionName = "SenparcXncfAIKernel:InferenceRuntime";

    public bool Enabled { get; set; }
    public bool RequireCanary { get; set; } = true;
    /// <summary>
    /// Limits the number of fixed, non-user-data requests in one publish Canary.
    /// </summary>
    public int CanaryRequestCount { get; set; } = 3;
    /// <summary>
    /// Allows a bounded number of failed requests in the Canary window.
    /// </summary>
    public int CanaryMaxFailures { get; set; }
    /// <summary>
    /// Rejects the window when any response exceeds this duration. Zero disables this threshold.
    /// </summary>
    public int CanaryMaxResponseMilliseconds { get; set; } = 5000;
    public string[] AllowedHosts { get; set; } = [];
    public Dictionary<string, FineTuningInferenceRuntimeProfile> Profiles { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// Identifies an inference endpoint and an external secret-store alias.
/// </summary>
public sealed class FineTuningInferenceRuntimeProfile
{
    public string Endpoint { get; set; } = "";
    public string SecretAlias { get; set; } = "";
    public bool Enabled { get; set; } = true;
    /// <summary>
    /// Explicit tenant allow-list for this Runtime profile.
    /// </summary>
    public int[] AllowedTenantIds { get; set; } = [];

    /// <summary>
    /// Explicit infrastructure override for intentionally shared Runtime profiles.
    /// </summary>
    public bool AllowAllTenants { get; set; }

    /// <summary>
    /// Determines whether one tenant may use this Runtime profile.
    /// </summary>
    public bool AllowsTenant(int tenantId) =>
        tenantId >= 0
        && (AllowAllTenants || AllowedTenantIds?.Contains(tenantId) == true);
}
