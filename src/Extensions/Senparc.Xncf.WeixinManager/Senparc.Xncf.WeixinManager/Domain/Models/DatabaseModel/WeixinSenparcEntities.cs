/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinSenparcEntities.cs
    File description: Provides weixin senparc entities behavior for the module.

    Created by: Senparc - 20250712

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

----------------------------------------------------------------*/

﻿/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinSenparcEntities.cs
    File description: WeixinSenparcEntities related implementation

    Created by: Senparc - 20250712

    Modified by: Senparc - 20261225
    Change description: Expose customer-service entities as DbSet properties for NCF repository entity-set discovery.

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261005
    Change description: v0.24.9 0.24.9 Merge branch 'Developer-MAF-V3-Spark' of https://github.com/NeuCharFramework/NcfPackageSources into Developer-MAF-V3-Spark

    Modified by: Senparc - 20261103
    Change description: v0.24.16 add WeixinClawBindingProfile management and UI enhancements

    Modified by: Senparc - 20261119
    Change description: v0.25.1 Localized Weixin account and administration surfaces

    Modified by: Senparc - 20261216
    Change description: v1.1.0-preview.5 Add Weixin platform account persistence and migrations

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Database;
using Senparc.Ncf.XncfBase;
using Senparc.Ncf.XncfBase.Database;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel
{
    public class WeixinSenparcEntities : XncfDatabaseDbContext
    {
        public DbSet<MpAccount> MpAccounts { get; set; }
        public DbSet<WeixinUser> WeixinUsers { get; set; }
        public DbSet<UserTag> UserTags { get; set; }
        public DbSet<UserTag_WeixinUser> UserTags_WeixinUsers { get; set; }
        public DbSet<WeixinClawAccount> WeixinClawAccounts { get; set; }
        public DbSet<WeixinClawMessageReceipt> WeixinClawMessageReceipts { get; set; }
        public DbSet<WeixinClawMessageRecord> WeixinClawMessageRecords { get; set; }
        public DbSet<WeixinClawBindingProfile> WeixinClawBindingProfiles { get; set; }
        public DbSet<WeixinPlatformAccount> WeixinPlatformAccounts { get; set; }
        public DbSet<WeixinAuditLog> WeixinAuditLogs { get; set; }
        public DbSet<WeixinPaymentRecord> WeixinPaymentRecords { get; set; }
        public DbSet<WeixinMediaAsset> WeixinMediaAssets { get; set; }
        public DbSet<WeixinArticle> WeixinArticles { get; set; }
        public DbSet<WeixinArticleVersion> WeixinArticleVersions { get; set; }
        public DbSet<WeixinArticlePublishRecord> WeixinArticlePublishRecords { get; set; }
        public DbSet<WeixinMenuVersion> WeixinMenuVersions { get; set; }
        public DbSet<WeixinAutoReplyRule> WeixinAutoReplyRules { get; set; }
        public DbSet<WeixinMessageRecord> WeixinMessageRecords { get; set; }
        public DbSet<WeixinTemplateMessageTask> WeixinTemplateMessageTasks { get; set; }
        public DbSet<WeixinGroupMessageTask> WeixinGroupMessageTasks { get; set; }
        public DbSet<WeixinAnalyticsSnapshot> WeixinAnalyticsSnapshots { get; set; }
        public DbSet<WeixinQrCodeCampaign> WeixinQrCodeCampaigns { get; set; }
        public DbSet<WeixinCustomerServiceConversation> WeixinCustomerServiceConversations { get; set; }
        public DbSet<WeixinCustomerServiceMessage> WeixinCustomerServiceMessages { get; set; }
        public DbSet<WeixinOpenPlatformAuthorizer> WeixinOpenPlatformAuthorizers { get; set; }

        public WeixinSenparcEntities(DbContextOptions dbContextOptions) : base(dbContextOptions)
        {
        }
    }
}
