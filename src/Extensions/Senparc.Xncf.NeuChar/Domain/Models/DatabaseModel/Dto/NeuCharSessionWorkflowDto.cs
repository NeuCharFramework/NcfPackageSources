/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharSessionWorkflowDto.cs
    File description: NeuCharSessionWorkflowDto.cs related implementation

    Created by: Senparc - 20260821

    Modified by: Senparc - 20260822
    Change description: v0.6.0 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuChar

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.Collections.Generic;

namespace Senparc.Xncf.NeuChar.Domain.Models.DatabaseModel.Dto;

public sealed class NeuCharSessionWorkflowDto : DtoBase<int>
{
    public int SessionId { get; set; }
    public int WorkflowId { get; set; }
    public string WorkflowName { get; set; }
    public string WorkflowDescription { get; set; }
    public DateTime AddedTime { get; set; }
    public List<WorkflowFunctionCallingParameterDto> Parameters { get; set; } = new();

    public static NeuCharSessionWorkflowDto CreateFromEntity(NeuCharSessionWorkflow entity) =>
        entity == null
            ? null
            : new NeuCharSessionWorkflowDto
            {
                Id = entity.Id,
                AddTime = entity.AddTime,
                LastUpdateTime = entity.LastUpdateTime,
                TenantId = entity.TenantId,
                Flag = entity.Flag,
                SessionId = entity.SessionId,
                WorkflowId = entity.WorkflowId,
                WorkflowName = entity.WorkflowName,
                WorkflowDescription = entity.WorkflowDescription,
                AddedTime = entity.AddedTime
            };
}

public sealed class WorkflowFunctionCallingParameterDto
{
    public string Name { get; set; }
    public string Description { get; set; }
}
