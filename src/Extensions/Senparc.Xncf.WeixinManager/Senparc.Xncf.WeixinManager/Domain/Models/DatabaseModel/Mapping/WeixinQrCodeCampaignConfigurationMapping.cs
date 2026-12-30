using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    public class WeixinQrCodeCampaignConfigurationMapping : ConfigurationMappingWithIdBase<WeixinQrCodeCampaign, int>
    {
        public override void Configure(EntityTypeBuilder<WeixinQrCodeCampaign> builder)
        {
            base.Configure(builder);
            builder.HasIndex(z => new { z.MpAccountId, z.SceneValue }).IsUnique();
            builder.HasIndex(z => new { z.MpAccountId, z.Status });
        }
    }
}
