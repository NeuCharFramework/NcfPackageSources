/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinAutoReplyRuleConfigurationMapping.cs
    File description: EF mapping for official-account auto-reply rules.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261225
    Change description: Store reply content in provider-appropriate Unicode long-text columns.

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    public class WeixinAutoReplyRuleConfigurationMapping : ConfigurationMappingWithIdBase<WeixinAutoReplyRule, int>
    {
        public override void Configure(EntityTypeBuilder<WeixinAutoReplyRule> builder)
        {
            base.Configure(builder);
            builder.Property(z => z.ReplyContent).HasColumnType(WeixinColumnTypeHelper.UnicodeLongText);
            builder.HasIndex(z => new { z.MpAccountId, z.TriggerType, z.Enabled, z.Priority });
        }
    }
}
