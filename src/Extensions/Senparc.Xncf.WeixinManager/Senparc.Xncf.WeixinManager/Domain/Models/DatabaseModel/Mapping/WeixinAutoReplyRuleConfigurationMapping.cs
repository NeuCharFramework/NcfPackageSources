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
            builder.Property(z => z.ReplyContent).HasColumnType("TEXT");
            builder.HasIndex(z => new { z.MpAccountId, z.TriggerType, z.Enabled, z.Priority });
        }
    }
}
