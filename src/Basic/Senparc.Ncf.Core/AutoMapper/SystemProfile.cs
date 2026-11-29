/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: SystemProfile.cs
    File description: SystemProfile related implementation

    Created by: Senparc - 20200724

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.31.1-preview12 Improved core module metadata, localization support, and source comments

    Modified by: Senparc - 20261127
    Change description: v0.31.1.2-preview13 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using AutoMapper;
using Microsoft.AspNetCore.Mvc.Rendering;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Core.Models.DataBaseModel;
using System;
using System.Collections.Generic;
using System.Text;

namespace Senparc.Ncf.Core.AutoMapper
{
    /// <summary>
    /// Defines the core AutoMapper projections between system entities, DTOs, and UI models.
    /// </summary>
    public class SystemProfile : Profile
    {
        /// <summary>
        /// Initializes the core entity-to-DTO and entity-to-select-list mappings.
        /// </summary>
        public SystemProfile()
        {
            CreateMap<SysMenu, SelectListItem>().ForMember(_ => _.Text, opt => opt.MapFrom(_ => _.MenuName))
               .ForMember(_ => _.Value, opt => opt.MapFrom(_ => _.Id));
            CreateMap<SysRolePermission, SysPermissionDto>();
            CreateMap<SysMenu, SysMenuDto>().ForMember(_ => _.IsMenu, opt => opt.MapFrom(_ => true));
            CreateMap<SysButton, SysMenuDto>().ForMember(_ => _.IsMenu, opt => opt.MapFrom(_ => false))
                .ForMember(_ => _.MenuName, opt => opt.MapFrom(_ => _.ButtonName))
                .ForMember(_ => _.ParentId, opt => opt.MapFrom(_ => _.MenuId))
                .ForMember(_ => _.Sort, opt => opt.MapFrom(_ => 0))
                .ForMember(_ => _.Url, opt => opt.MapFrom(_ => _.Url))
                .ForMember(_ => _.Visible, opt => opt.MapFrom(_ => true))
                .ForMember(_ => _.Id, opt => opt.MapFrom(_ => _.Id))
                .ForMember(_ => _.ResourceCode, opt => opt.MapFrom(_ => _.OpearMark));
            CreateMap<SysRole, SysRoleDto>();

            CreateMap<XncfModule, CreateOrUpdate_XncfModuleDto>();
            CreateMap<XncfModule, XncfModuleDto>();
        }
    }
}
