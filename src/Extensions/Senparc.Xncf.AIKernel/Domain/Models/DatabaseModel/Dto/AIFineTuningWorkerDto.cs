/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AIFineTuningWorkerDto.cs
    File description: Related implementation.

    Created by: Senparc - 20261009

    Modified by: Senparc - 20261009
    Change description: v0.16.4 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.17.0 enhance Agent Studio, group configuration, and task management interactions

    Modified by: Senparc - 20261106
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.17.4 Localized AI fine-tuning and monitoring surfaces

    Modified by: Senparc - 20261127
    Change description: v0.17.4.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 fix: revert Senparc.AI version to 0.27.4 and enhance JSON action extraction

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using Senparc.Xncf.AIKernel.Domain.Models.FineTuning;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;

public sealed class AIFineTuningWorkerDto : DtoBase
{
    public int Id { get; set; }
    public string Alias { get; set; }
    public string Name { get; set; }
    public string Endpoint { get; set; }
    public int RequestTimeoutSeconds { get; set; }
    public bool Enabled { get; set; }
    public string Note { get; set; }
    public bool HasConfiguredSecret { get; set; }
    public bool Managed { get; set; }
    public string BindHost { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 8091;
    public string ModelsRoot { get; set; } = "";
    public string DataRoot { get; set; } = "";
    public string PythonPath { get; set; } = "";
    public string WorkerProjectPath { get; set; } = "";
    public bool AutoStart { get; set; }
    public string SecretPath { get; set; } = "";

    /// <summary>
    /// Initializes an empty Worker DTO for model binding.
    /// </summary>
    public AIFineTuningWorkerDto()
    {
    }

    /// <summary>
    /// Projects a Worker entity and its launch profile into a DTO.
    /// </summary>
    /// <param name="worker">The Worker entity.</param>
    /// <param name="hasConfiguredSecret">Whether a usable secret is configured.</param>
    public AIFineTuningWorkerDto(AIFineTuningWorker worker, bool hasConfiguredSecret)
    {
        Id = worker.Id;
        Alias = worker.Alias;
        Name = worker.Name;
        Endpoint = worker.Endpoint;
        RequestTimeoutSeconds = worker.RequestTimeoutSeconds;
        Enabled = worker.Enabled;
        Note = worker.Note;
        HasConfiguredSecret = hasConfiguredSecret;
        FineTuningLaunchProfile.TryFromJson(worker.LaunchProfileJson, out var profile);
        Managed = profile.Managed;
        BindHost = profile.BindHost;
        Port = profile.Port;
        ModelsRoot = profile.ModelsRoot;
        DataRoot = profile.DataRoot;
        PythonPath = profile.PythonPath;
        WorkerProjectPath = profile.WorkerProjectPath;
        AutoStart = profile.AutoStart;
        AddTime = worker.AddTime;
        LastUpdateTime = worker.LastUpdateTime;
        TenantId = worker.TenantId;
    }
}
