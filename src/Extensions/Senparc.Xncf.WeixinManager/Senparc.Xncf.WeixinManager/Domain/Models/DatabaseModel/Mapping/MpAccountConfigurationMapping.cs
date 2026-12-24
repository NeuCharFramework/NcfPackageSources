/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: MpAccountConfigurationMapping.cs
    File description: EF mapping for public-account operational defaults.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.Core.Models.DataBaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    public class MpAccountConfigurationMapping : ConfigurationMappingWithIdBase<MpAccount, int>
    {
        public override void Configure(EntityTypeBuilder<MpAccount> builder)
        {
            base.Configure(builder);
            builder.Property(z => z.Enabled).HasDefaultValue(true);
            builder.HasIndex(z => new { z.AppId, z.Enabled });
        }
    }
}
