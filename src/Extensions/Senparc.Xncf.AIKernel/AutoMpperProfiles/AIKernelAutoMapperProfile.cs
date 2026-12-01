/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AIKernelAutoMapperProfile.cs
    File description: AIKernelAutoMapperProfile related implementation

    Created by: Senparc - 20231229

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

----------------------------------------------------------------*/

using AutoMapper;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Core.Models.DataBaseModel;
using Senparc.Xncf.AIKernel;
using Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.AIKernel.Models;
using Senparc.Xncf.AIKernel.OHS.Local.PL;


namespace Senparc.Xncf.AIKernel.AutoMapperProfiles
{
    public class AIKernelAutoMapperProfile : Profile
    {
        /// <summary>
        /// Initializes AIKernel entity/DTO mapping definitions.
        /// </summary>
        public AIKernelAutoMapperProfile()
        {
            CreateMap<AIModel, AIModelDto>()
                .ForMember(
                    destination => destination.ApiKeyConfigured,
                    options => options.MapFrom(source => !string.IsNullOrWhiteSpace(source.ApiKey)));
            CreateMap<AIModelDto, AIModel>();
            
            CreateMap<AIModel_CreateOrEditRequest, AIModel>();

            CreateMap<AIVector, AIVectorDto>()
                .ForMember(
                    destination => destination.ConnectionStringConfigured,
                    options => options.MapFrom(source => !string.IsNullOrWhiteSpace(source.ConnectionString)));
            CreateMap<AIVectorDto, AIVector>();

            CreateMap<AIVector_CreateOrEditRequest, AIVector>();

            CreateMap<AITokenUsage, AITokenUsageDto>();
            CreateMap<AITokenUsageDto, AITokenUsage>();
            // CreateMap<AIModel, AIModel_GetDetailResponse>();
            // CreateMap<AIModel, AIModel_GetIdAndNameResponse>();
        }
    }
}
