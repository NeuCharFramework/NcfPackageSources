/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinManagerProfile.cs
    File description: WeixinManagerProfile related implementation

    Created by: Senparc - 20250712

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.25.1 Localized Weixin account and administration surfaces

    Modified by: Senparc - 20261127
    Change description: v0.25.1.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using AutoMapper;
using Senparc.Weixin.MP.AdvancedAPIs.UserTag;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using System;
using System.Collections.Generic;
using System.Text;

namespace Senparc.Xncf.WeixinManager.Domain.Models.AutoMapper
{
    public class WeixinManagerProfile : Profile
    {
        /// <summary>
        /// Initializes AutoMapper mappings for public accounts, users, tags, and user-tag links.
        /// </summary>
        public WeixinManagerProfile()
        {
            //MpAccount
            CreateMap<MpAccountDto, MpAccount>();
            CreateMap<MpAccount, MpAccountDto>()
                .ForMember(z => z.AppSecret, opt => opt.Ignore())
                .ForMember(z => z.Token, opt => opt.Ignore())
                .ForMember(z => z.EncodingAESKey, opt => opt.Ignore())
                .ForMember(z => z.HasCredentials, opt => opt.MapFrom(src => src.HasCredentials))
                .ForMember(z => z.LastConnectionSuccess, opt => opt.MapFrom(src => src.LastConnectionSuccess))
                .ForMember(z => z.LastConnectionCheckTime, opt => opt.MapFrom(src => src.LastConnectionCheckTime))
                .ForMember(z => z.LastConnectionErrorCode, opt => opt.MapFrom(src => src.LastConnectionErrorCode));
            //WeixinUser
            CreateMap<Weixin.MP.AdvancedAPIs.User.UserInfoJson, WeixinUser_UpdateFromApiDto>();
            CreateMap<WeixinUser_UpdateFromApiDto, WeixinUser>();
            CreateMap<WeixinUser, WeixinUser_UpdateFromApiDto>();
            CreateMap<WeixinUserDto, WeixinUser>();
            CreateMap<WeixinUser, WeixinUserDto>();
            //UserTag
            CreateMap<UserTag, UserTag_CreateOrUpdateDto>()
                    .ForSourceMember(z => z.Id, opt =>
                    {
                        //opt.Ignore();
                    });
            CreateMap<TagJson_Tag, UserTag_CreateOrUpdateDto>()
                    .ForMember(z => z.TagId, opt => opt.MapFrom(src => src.id));
            CreateMap<UserTag_CreateOrUpdateDto, UserTag>()
                    .ForMember(z => z.Id, opt =>
                    {
                        opt.Ignore();
                    });
            CreateMap<TagJson_Tag, UserTag>();
            //UserTag_WeixinUser
            CreateMap<UserTag_WeixinUserDto, UserTag_WeixinUser>();
            CreateMap<UserTag_WeixinUser, UserTag_WeixinUserDto>();
        }
    }
}
