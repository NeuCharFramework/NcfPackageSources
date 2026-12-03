/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AIModelDto.cs
    File description: AIModelDto related implementation

    Created by: Senparc - 20231220

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20260915
    Change description: v0.16.0 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.17.4 Localized AI fine-tuning and monitoring surfaces

    Modified by: Senparc - 20261127
    Change description: v0.17.4.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 fix: revert Senparc.AI version to 0.27.4 and enhance JSON action extraction

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System;
using Senparc.AI;
using Senparc.Ncf.Core.Models;
using Senparc.Xncf.AIKernel.Models;
using Senparc.Xncf.AIKernel.Domain.Models.Usage;
using System.Text.Json.Serialization;

namespace Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto
{
    public class AIModelDto : DtoBase
    {
        /// <summary>
        /// primary key ID
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// code
        /// </summary>
        public string Alias { get; set; }

        /// <summary>
        /// deployment name
        /// </summary>
        public string DeploymentName { get; set; }

        /// <summary>
        /// model name (required)
        /// </summary>
        public string ModelId { get; set; }

        /// <summary>
        /// Endpoint（must）
        /// </summary>
        public string Endpoint { get; set; }

        /// <summary>
        /// Gets or sets the AI platform provider.
        /// </summary>
        public AiPlatform AiPlatform { get; set; }
        /// <summary>
        /// modeltype
        /// </summary>
        public ConfigModelType ConfigModelType { get; set; }

        /// <summary>
        /// Gets or sets the JSON capability profile used by capability-aware routing.
        /// </summary>
        public string CapabilityProfileJson { get; set; }

        /// <summary>
        /// Gets the infrastructure-only Runtime profile alias used for secret resolution.
        /// </summary>
        [JsonIgnore]
        public string RuntimeProfileAlias { get; set; } = "";


        /// <summary>
        /// Gets or sets the provider organization identifier.
        /// </summary>
        public string OrganizationId { get; set; }

        /// <summary>
        /// Gets or sets the provider credential for internal server-side execution.
        /// </summary>
        [JsonIgnore]
        public string ApiKey { get; set; }

        /// <summary>
        /// Gets whether a provider credential is configured without exposing the credential.
        /// </summary>
        public bool ApiKeyConfigured { get; set; }

        /// <summary>
        /// Gets or sets the provider API version.
        /// </summary>
        public string ApiVersion { get; set; }

        /// <summary>
        /// Note (optional)
        /// </summary>
        public string Note { get; set; }

        /// <summary>
        /// Gets or sets the model token limit.
        /// </summary>
        public int MaxToken { get; set; }

        /// <summary>
        /// whether shared
        /// </summary>
        public bool IsShared { get; set; } = false;

        /// <summary>
        /// whether displayed
        /// </summary>
        public bool Show { get;  set; }
        
        /// <summary>
        /// Token usestatistics
        /// </summary>
        public AITokenModelUsage Usage { get; set; }

        /// <summary>
        /// Initializes an empty AI model DTO for binding.
        /// </summary>
        public AIModelDto()
        {
        }

        /// <summary>
        /// Projects an AI model entity into a transport DTO, including metadata and usage fields.
        /// </summary>
        /// <param name="aIModel">The model entity to project.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="aIModel"/> is null.</exception>
        public AIModelDto(AIModel aIModel)
        {
            Id = aIModel.Id;
            Alias = aIModel.Alias;
            ModelId = aIModel.ModelId;
            DeploymentName = aIModel.DeploymentName;
            Endpoint = aIModel.Endpoint;
            AiPlatform = aIModel.AiPlatform;
            ConfigModelType = aIModel.ConfigModelType;
            CapabilityProfileJson = aIModel.CapabilityProfileJson;
            RuntimeProfileAlias = aIModel.RuntimeProfileAlias;
            OrganizationId = aIModel.OrganizationId;
            ApiKey = aIModel.ApiKey;
            ApiKeyConfigured = !string.IsNullOrWhiteSpace(aIModel.ApiKey);
            ApiVersion = aIModel.ApiVersion;
            Note = aIModel.Note;
            MaxToken = aIModel.MaxToken;
            IsShared = aIModel.IsShared;
            Show = aIModel.Show;
            
            AddTime = aIModel.AddTime;
            LastUpdateTime = aIModel.LastUpdateTime;
            TenantId = aIModel.TenantId;
        }
    }
}
