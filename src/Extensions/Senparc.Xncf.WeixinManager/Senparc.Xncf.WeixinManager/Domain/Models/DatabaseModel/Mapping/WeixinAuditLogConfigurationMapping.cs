/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinAuditLogConfigurationMapping.cs
    File description: Provides weixin audit log configuration mapping behavior for the module.

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models.DataBaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    public class WeixinAuditLogConfigurationMapping : ConfigurationMappingWithIdBase<WeixinAuditLog, int>
    {
        public override void Configure(EntityTypeBuilder<WeixinAuditLog> builder)
        {
            base.Configure(builder);
            builder.HasIndex(z => new { z.AccountId, z.AddTime });
            builder.HasIndex(z => z.Action);
        }
    }
}
