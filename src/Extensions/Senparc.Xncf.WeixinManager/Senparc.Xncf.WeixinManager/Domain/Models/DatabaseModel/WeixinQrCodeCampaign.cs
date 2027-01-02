/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinQrCodeCampaign.cs
    File description: Stores official-account QR-code campaigns.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel
{
    [Table(Register.DATABASE_PREFIX + nameof(WeixinQrCodeCampaign))]
    [Serializable]
    public class WeixinQrCodeCampaign : EntityBase<int>
    {
        public int MpAccountId { get; private set; }

        [Required, MaxLength(120)]
        public string Name { get; private set; }

        [Required, MaxLength(30)]
        public string SceneType { get; private set; }

        [Required, MaxLength(100)]
        public string SceneValue { get; private set; }

        [MaxLength(500)]
        public string Ticket { get; private set; }

        [MaxLength(2000)]
        public string QrUrl { get; private set; }

        public DateTime? ExpireAt { get; private set; }
        public int ScanCount { get; private set; }
        public DateTime? LastScanAt { get; private set; }

        [Required, MaxLength(30)]
        public string Status { get; private set; }

        private WeixinQrCodeCampaign() { }

        public WeixinQrCodeCampaign(int mpAccountId, string name, string sceneType,
            string sceneValue, DateTime? expireAt)
        {
            MpAccountId = mpAccountId;
            Name = name?.Trim();
            SceneType = sceneType?.Trim();
            SceneValue = sceneValue?.Trim();
            ExpireAt = expireAt;
            Status = "draft";
            SetUpdateTime();
        }

        public void MarkReady(string ticket, string qrUrl)
        {
            Ticket = ticket?.Trim();
            QrUrl = qrUrl?.Trim();
            Status = "ready";
            SetUpdateTime();
        }

        public void MarkScan()
        {
            ScanCount++;
            LastScanAt = DateTime.UtcNow;
            SetUpdateTime();
        }
    }
}
