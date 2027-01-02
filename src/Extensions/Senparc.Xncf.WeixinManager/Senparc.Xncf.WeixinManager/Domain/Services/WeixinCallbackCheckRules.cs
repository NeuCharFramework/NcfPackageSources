/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinCallbackCheckRules.cs
    File description: Validation rules for official-account callback checks.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using System;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Applies official Weixin callback-check action and operator values.
    /// </summary>
    public static class WeixinCallbackCheckRules
    {
        public static string NormalizeAction(string action)
        {
            var value = (action ?? string.Empty).Trim().ToLowerInvariant();
            if (value is "dns" or "ping" or "all")
            {
                return value;
            }

            throw new InvalidOperationException(WeixinManagerResource.Get(
                "Account.CallbackCheckInvalid", "Choose dns, ping, or all for the callback check."));
        }

        public static string NormalizeOperator(string checkOperator)
        {
            var value = (checkOperator ?? string.Empty).Trim().ToUpperInvariant();
            if (value is "CHINANET" or "UNICOM" or "CAP" or "DEFAULT")
            {
                return value;
            }

            throw new InvalidOperationException(WeixinManagerResource.Get(
                "Account.CallbackCheckInvalid", "Choose a supported callback-check operator."));
        }
    }
}
