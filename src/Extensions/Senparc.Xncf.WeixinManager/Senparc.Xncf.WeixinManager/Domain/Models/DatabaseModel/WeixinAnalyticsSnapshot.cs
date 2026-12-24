/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinAnalyticsSnapshot.cs
    File description: Stores official-account analytics snapshots.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel
{
    [Table(Register.DATABASE_PREFIX + nameof(WeixinAnalyticsSnapshot))]
    [Serializable]
    public class WeixinAnalyticsSnapshot : EntityBase<int>
    {
        public int MpAccountId { get; private set; }
        public DateTime SnapshotDate { get; private set; }

        [Required, MaxLength(50)]
        public string MetricType { get; private set; }

        [Required]
        public string DataJson { get; private set; }

        [MaxLength(30)]
        public string Status { get; private set; }

        [MaxLength(1000)]
        public string ErrorMessage { get; private set; }

        private WeixinAnalyticsSnapshot() { }

        public WeixinAnalyticsSnapshot(int mpAccountId, DateTime snapshotDate,
            string metricType, string dataJson)
        {
            MpAccountId = mpAccountId;
            SnapshotDate = snapshotDate.Date;
            MetricType = metricType?.Trim();
            DataJson = dataJson ?? string.Empty;
            Status = "ready";
            SetUpdateTime();
        }

        public void UpdateData(string dataJson)
        {
            DataJson = dataJson ?? string.Empty;
            Status = "ready";
            ErrorMessage = null;
            SetUpdateTime();
        }
    }
}
