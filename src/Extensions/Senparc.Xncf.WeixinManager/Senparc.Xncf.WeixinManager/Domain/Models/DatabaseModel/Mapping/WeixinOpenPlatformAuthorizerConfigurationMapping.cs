/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinOpenPlatformAuthorizerConfigurationMapping.cs
    File description: Maps Open Platform authorizer persistence.

    Created by: Senparc - 20261226

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    public sealed class WeixinOpenPlatformAuthorizerConfigurationMapping
        : ConfigurationMappingWithIdBase<WeixinOpenPlatformAuthorizer, int>
    {
        public override void Configure(EntityTypeBuilder<WeixinOpenPlatformAuthorizer> builder)
        {
            base.Configure(builder);
            builder.HasIndex(z => new { z.PlatformAccountId, z.AuthorizerAppId }).IsUnique();
            builder.HasIndex(z => z.Enabled);
            builder.Property(z => z.FuncInfoJson).HasMaxLength(4000);
        }
    }
}
