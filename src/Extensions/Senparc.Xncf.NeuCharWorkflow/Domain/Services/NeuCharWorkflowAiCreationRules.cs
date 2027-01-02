/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: NeuCharWorkflowAiCreationRules.cs
    File description: bounded trigger rules for AI-created Workflows

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.0-preview.6 Align the module-reported version with the package version.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Senparc.Xncf.NeuCharWorkflow.Domain.Services;

/// <summary>
/// Keeps AI Workflow creation on unattended-safe triggers: manual runs and
/// daily fixed-time schedules. Interval-second, webhook, chat, and human-input
/// graphs stay outside this boundary.
/// </summary>
public static class NeuCharWorkflowAiCreationRules
{
    public static readonly HashSet<string> AllowedNodeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "manual-trigger", "interval-trigger", "function", "delay", "condition", "aggregate", "merge",
        "parallel", "loop", "loop-end", "console", "neubell", "end"
    };

    public static readonly IReadOnlyList<string> AllowedTriggerTypes = new[] { "manual", "interval" };

    public static NeuCharWorkflowAiTriggerNormalization NormalizeTrigger(string? triggerType, string? triggerConfigJson)
    {
        var normalizedType = string.IsNullOrWhiteSpace(triggerType)
            ? "manual"
            : triggerType.Trim().ToLowerInvariant();

        if (normalizedType == "manual")
        {
            return NeuCharWorkflowAiTriggerNormalization.Ok("manual", "manual-trigger", "{}");
        }

        if (normalizedType != "interval")
        {
            return NeuCharWorkflowAiTriggerNormalization.Fail(
                "trigger-not-allowed",
                "AI-created Workflows support a manual trigger or a daily fixed-time trigger.");
        }

        JsonObject config;
        try
        {
            config = JsonNode.Parse(string.IsNullOrWhiteSpace(triggerConfigJson) ? "{}" : triggerConfigJson) as JsonObject
                ?? new JsonObject();
        }
        catch (JsonException)
        {
            return NeuCharWorkflowAiTriggerNormalization.Fail(
                "invalid-schedule",
                "Daily schedule configuration must be valid JSON.");
        }

        if (!string.Equals(config["scheduleMode"]?.GetValue<string>(), "daily", StringComparison.OrdinalIgnoreCase))
        {
            return NeuCharWorkflowAiTriggerNormalization.Fail(
                "daily-schedule-required",
                "AI-created scheduled Workflows must use a daily fixed-time schedule.");
        }

        var dailyHour = ReadInt(config, "dailyHour", 9);
        var dailyMinute = ReadInt(config, "dailyMinute", 0);
        if (dailyHour is < 0 or > 23 || dailyMinute is < 0 or > 59)
        {
            return NeuCharWorkflowAiTriggerNormalization.Fail(
                "invalid-schedule",
                "Daily schedule time is invalid.");
        }

        var timeZone = config["timeZone"]?.GetValue<string>()?.Trim();
        if (string.IsNullOrWhiteSpace(timeZone))
        {
            timeZone = ResolveDefaultTimeZone();
        }

        if (!IsKnownTimeZone(timeZone))
        {
            return NeuCharWorkflowAiTriggerNormalization.Fail(
                "invalid-schedule",
                $"The time zone '{timeZone}' is not available on this host.");
        }

        var normalizedConfig = JsonSerializer.Serialize(new
        {
            scheduleMode = "daily",
            dailyHour,
            dailyMinute,
            timeZone
        });
        return NeuCharWorkflowAiTriggerNormalization.Ok("interval", "interval-trigger", normalizedConfig);
    }

    private static int ReadInt(JsonObject config, string key, int fallback)
    {
        if (!config.TryGetPropertyValue(key, out var value) || value == null)
        {
            return fallback;
        }

        try
        {
            return value.GetValue<int>();
        }
        catch (Exception ex) when (ex is InvalidOperationException or FormatException or InvalidCastException)
        {
            return int.TryParse(value.ToString(), out var parsed) ? parsed : fallback;
        }
    }

    private static string ResolveDefaultTimeZone()
    {
        var localId = TimeZoneInfo.Local.Id;
        if (TimeZoneInfo.TryConvertWindowsIdToIanaId(localId, out var ianaId) && !string.IsNullOrWhiteSpace(ianaId))
        {
            return ianaId;
        }

        return string.IsNullOrWhiteSpace(localId) ? "UTC" : localId;
    }

    private static bool IsKnownTimeZone(string timeZone)
    {
        try
        {
            TimeZoneInfo.FindSystemTimeZoneById(timeZone);
            return true;
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            if (!TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZone, out var windowsId))
            {
                return false;
            }

            try
            {
                TimeZoneInfo.FindSystemTimeZoneById(windowsId);
                return true;
            }
            catch (Exception convertedEx) when (convertedEx is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                return false;
            }
        }
    }
}

public sealed record NeuCharWorkflowAiTriggerNormalization(
    bool Success,
    string TriggerType,
    string TriggerNodeType,
    string TriggerConfigJson,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static NeuCharWorkflowAiTriggerNormalization Ok(
        string triggerType,
        string triggerNodeType,
        string triggerConfigJson) =>
        new(true, triggerType, triggerNodeType, triggerConfigJson);

    public static NeuCharWorkflowAiTriggerNormalization Fail(string errorCode, string errorMessage) =>
        new(false, string.Empty, string.Empty, "{}", errorCode, errorMessage);
}
