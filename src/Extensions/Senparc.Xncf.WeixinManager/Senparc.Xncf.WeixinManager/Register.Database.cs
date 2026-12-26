/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Register.Database.cs
    File description: Registers the Senparc.Xncf.WeixinManager module services.

    Created by: Senparc - 20250712

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

----------------------------------------------------------------*/

﻿/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Register.Database.cs
    File description: Register.Database related implementation

    Created by: Senparc - 20250712

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261005
    Change description: v0.24.9 0.24.9 Merge branch 'Developer-MAF-V3-Spark' of https://github.com/NeuCharFramework/NcfPackageSources into Developer-MAF-V3-Spark

    Modified by: Senparc - 20261103
    Change description: v0.24.16 enhance WeixinClaw media handling and UI improvements

    Modified by: Senparc - 20261119
    Change description: v0.25.1 Localized Weixin account and administration surfaces

    Modified by: Senparc - 20261127
    Change description: v0.25.1.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261216
    Change description: v1.1.0-preview.5 Register Weixin platform account database services

----------------------------------------------------------------*/

using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Database;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping;

namespace Senparc.Xncf.WeixinManager
{
    public partial class Register : IXncfDatabase  //register the XNCF module database (optional)
    {
        #region Legacy section

        /// <summary>
        /// Applies Weixin account, user, tag, and WeixinClaw entity mappings.
        /// </summary>
        /// <param name="modelBuilder">The Entity Framework Core model builder.</param>
        public void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfiguration(new UserTag_WeixinUserConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinUserConfigurationMapping());
            modelBuilder.ApplyConfiguration(new UserTagConfigurationMapping());
            modelBuilder.ApplyConfiguration(new MpAccountConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinClawConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinClawMessageReceiptConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinClawMessageRecordConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinClawBindingProfileConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinAuditLogConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinMediaAssetConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinArticleConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinArticleVersionConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinArticlePublishRecordConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinMenuVersionConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinAutoReplyRuleConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinMessageRecordConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinTemplateMessageTaskConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinGroupMessageTaskConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinAnalyticsSnapshotConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinQrCodeCampaignConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinCustomerServiceConversationConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinCustomerServiceMessageConfigurationMapping());
            modelBuilder.ApplyConfiguration(new WeixinOpenPlatformAuthorizerConfigurationMapping());
        }

        /// <summary>
        /// Registers Weixin DTOs and database-related services required by the module.
        /// </summary>
        /// <param name="services">The application service collection.</param>
        public void AddXncfDatabaseModule(IServiceCollection services)
        {
            //services.AddScoped<MpAccount>();
            services.AddScoped<MpAccountDto>();
            services.AddScoped<MpAccount_CreateOrUpdateDto>();

            //services.AddScoped<WeixinUser>();
            services.AddScoped<WeixinUserDto>();
            services.AddScoped<WeixinClawAccountDto>();
            services.AddScoped<WeixinClawMessageRecordDto>();
            services.AddScoped<WeixinClawConversationDto>();
            services.AddScoped<WeixinClawBindingProfileDto>();
            services.AddScoped<WeixinPlatformAccountDto>();

            //services.AddScoped<UserTag>();
            //services.AddScoped<UserTag_WeixinUser>();


            //base.AddAutoMapMapping(profile =>
            //{
            //});
        }

        public const string DATABASE_PREFIX = "WeixinManager_";

        public string DatabaseUniquePrefix => DATABASE_PREFIX;

        public Type XncfDatabaseDbContextType => typeof(WeixinSenparcEntities);

        public Type TryGetXncfDatabaseDbContextType => MultipleDatabasePool.Instance.GetXncfDbContextType(this);


        #endregion
    }
}
