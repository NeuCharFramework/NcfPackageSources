/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: SystemConfigService.cs
    File description: SystemConfigService related implementation

    Created by: Senparc - 20211128

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20260804
    Change description: v0.15.3-preview6 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.15.14 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.15.14.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Copilot - 20261214
    Change description: Avoid logging system configuration credentials.

    Modified by: Senparc - 20261215
    Change description: v1.0.2-preview.3 Improve system configuration logging.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Senparc.CO2NET.Extensions;
using Senparc.CO2NET.Trace;
using Senparc.Ncf.Core.Cache;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Log;
using Senparc.Ncf.Service;
using Senparc.NeuChar.App.AppStore;
using Senparc.Xncf.SystemManager.ACL.Repository;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Senparc.Xncf.SystemManager.Domain.Service
{
    public class SystemConfigService : ClientServiceBase<SystemConfig>/*, ISystemConfigService*/
    {
        /// <summary>
        /// Initializes the system configuration service.
        /// </summary>
        /// <param name="systemConfigRepo">The system configuration repository.</param>
        /// <param name="serviceProvider">The dependency provider used by the base service.</param>
        public SystemConfigService(SystemConfigRepository systemConfigRepo, IServiceProvider serviceProvider)
            : base(systemConfigRepo, serviceProvider)
        {

        }

        /// <summary>
        /// Validates NeuChar App credentials against the remote AppStore and persists the returned account data.
        /// </summary>
        /// <param name="neuCharAppKey">The NeuChar application key.</param>
        /// <param name="neuCharAppSecret">The NeuChar application secret.</param>
        /// <returns>A localized validation/persistence result message.</returns>
        public async Task<string> UpdateNeuCharAccount(string neuCharAppKey, string neuCharAppSecret)
        {
            var developerId = 0;
            string appKey = null;
            string appSecret = null;

            var systemConfig = await base.GetObjectAsync(z => true);

            if (!neuCharAppKey.IsNullOrEmpty() && !neuCharAppSecret.IsNullOrEmpty())
            {

                var passportUrl = $"{Senparc.NeuChar.App.AppStore.Config.DefaultDomainName}/App/Api/GetPassport";
                //Console.WriteLine("passport:" + (passportUrl));

                var data = new Dictionary<string, string>() {
                    { "appKey",neuCharAppKey },
                    { "secret" ,neuCharAppSecret}
                  };

                var messageResult = await Senparc.CO2NET.HttpUtility.Post.PostFileGetJsonAsync<PassportResult>(_serviceProvider, passportUrl, postDataDictionary: data, encoding: Encoding.UTF8);

                if (messageResult.Result == AppResultKind.成功)
                {
                    developerId = messageResult.Data.DeveloperId;
                    appKey = messageResult.Data.AppKey;
                    appSecret = messageResult.Data.Secret;
                    systemConfig.UpdateNeuCharAccount(developerId, appKey, appSecret);
                    await this.SaveObjectAsync(systemConfig);

                    SenparcTrace.SendCustomLog("完成开发者信息认证", $"DeveloperId:{developerId}");

                    return "核验成功！信息已保存！";
                }
                else
                {
                    return "AppKey 或 AppSecret 不正确！错误信息未被记录，请重新设置！";
                }
            }
            else
            {
                return "请提供有效的 AppKey 或 AppSecret！";
            }
        }

        /// <summary>
        /// Creates initial system configuration when no configuration exists.
        /// </summary>
        /// <param name="systemName">Optional initial system name.</param>
        /// <returns>The existing or newly initialized configuration, according to the current service behavior.</returns>
        public SystemConfig Init(string systemName = null)
        {
            var systemConfig = GetObject(z => true);
            if (systemConfig != null)
            {
                return null;
            }

            var developerId = 0;
            string appKey = null;
            string appSecret = null;
            systemName ??= "NCF - Template Project";

            systemConfig = new SystemConfig(
                systemName,
                null,
                null,
                null,
                false,
                developerId,
                appKey,
                appSecret,
                SystemConfig.CreateDefaultFooterContent());
            SaveObject(systemConfig);

            return systemConfig;
        }

        public override void SaveObject(SystemConfig obj)
        {
            base.SaveObject(obj);
            LogUtility.WebLogger.InfoFormat("SystemConfig 被编辑（ID：{0}）", obj.Id);

            //clear the cache
            var fullSystemConfigCache = _serviceProvider.GetService<FullSystemConfigCache>();

            using (fullSystemConfigCache.Cache.BeginCacheLock(FullSystemConfigCache.CACHE_KEY, ""))
            {
                fullSystemConfigCache.RemoveCache();
            }
        }

        public override async Task SaveObjectAsync(SystemConfig obj)
        {
            await base.SaveObjectAsync(obj);
            LogUtility.WebLogger.InfoFormat("SystemConfig 被编辑（ID：{0}）", obj.Id);

            //clear the cache
            var fullSystemConfigCache = _serviceProvider.GetService<FullSystemConfigCache>();

            using (await fullSystemConfigCache.Cache.BeginCacheLockAsync(FullSystemConfigCache.CACHE_KEY, ""))
            {
                fullSystemConfigCache.RemoveCache();
            }
        }
    }
}

