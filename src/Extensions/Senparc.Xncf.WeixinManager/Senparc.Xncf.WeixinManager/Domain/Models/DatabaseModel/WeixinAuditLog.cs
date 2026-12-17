/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinAuditLog.cs
    File description: Provides weixin audit log behavior for the module.

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

----------------------------------------------------------------*/

﻿using Senparc.Ncf.Core.Models;
using Senparc.Weixin;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel
{
    [Table(Register.DATABASE_PREFIX + nameof(WeixinAuditLog))]
    [Serializable]
    public class WeixinAuditLog : EntityBase<int>
    {
        public int AccountId { get; private set; }
        public PlatformType PlatformType { get; private set; }

        [Required, MaxLength(100)]
        public string OperatorName { get; private set; }

        [Required, MaxLength(100)]
        public string Action { get; private set; }

        public bool Success { get; private set; }

        [MaxLength(200)]
        public string Detail { get; private set; }

        [MaxLength(100)]
        public string ErrorCode { get; private set; }

        private WeixinAuditLog() { }

        public static WeixinAuditLog Create(int accountId, PlatformType platformType, string operatorName,
            string action, bool success, string detail = null, string errorCode = null)
        {
            var item = new WeixinAuditLog
            {
                AccountId = accountId,
                PlatformType = platformType,
                OperatorName = string.IsNullOrWhiteSpace(operatorName) ? "unknown" : operatorName.Trim().Substring(0, Math.Min(100, operatorName.Trim().Length)),
                Action = action?.Trim()?.Substring(0, Math.Min(100, action?.Trim()?.Length ?? 0)),
                Success = success,
                Detail = detail?.Trim()?.Substring(0, Math.Min(200, detail?.Trim()?.Length ?? 0)),
                ErrorCode = errorCode?.Trim()?.Substring(0, Math.Min(100, errorCode?.Trim()?.Length ?? 0))
            };
            return item;
        }
    }
}
