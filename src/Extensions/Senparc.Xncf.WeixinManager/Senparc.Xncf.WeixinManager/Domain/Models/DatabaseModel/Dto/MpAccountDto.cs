/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: MpAccountDto.cs
    File description: MpAccountDto related implementation

    Created by: Senparc - 20250712

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.25.1 Localized Weixin account and administration surfaces

----------------------------------------------------------------*/

using AutoMapper;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Core.Models.DataBaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto
{

    public class MpAccountDto_WithName : MpAccountDto
    {
        public string MessageHandlerName { get; set; }
    }

    public class MpAccountDto : MpAccount_CreateOrUpdateDto
    {
        //[IgnoreMap]
        public int Id { get; set; }
    }

    public class MpAccount_CreateOrUpdateDto : DtoBase
    {
        [MaxLength(200)]
        public string Logo { get; set; }
        [Required]
        [MaxLength(100)]
        [Display(Name = "公众号名称")]
        public string Name { get; set; }
        [Required]
        [MaxLength(100)]
        public string AppId { get; set; }
        [Required]
        [MaxLength(100)]
        public string AppSecret { get; set; }
        [Required]
        [MaxLength(500)]
        public string Token { get; set; }
        [MaxLength(500)]
        public string EncodingAESKey { get; set; }
        [MaxLength(100)]
        public string PromptRangeCode { get; set; }

        /// <summary>
        /// Gets whether an AppSecret is already configured. This is a status flag only;
        /// secret values are never returned by account queries.
        /// </summary>
        public bool HasCredentials { get; set; }

        /// <summary>
        /// Gets the most recent connectivity-check status without exposing provider payloads.
        /// </summary>
        public bool? LastConnectionSuccess { get; set; }

        public DateTime? LastConnectionCheckTime { get; set; }

        public string LastConnectionErrorCode { get; set; }

        public IList<WeixinUser> WeixinUsers { get; set; }
    }
}
