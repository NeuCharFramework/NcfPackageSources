/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: DatabaseUpdateAppService.cs
    File description: DatabaseUpdateAppService related implementation

    Created by: Senparc - 20211014

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20260717
    Change description: v0.26.0-preview2 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.27.13 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.27.13.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Senparc.Xncf.DatabaseToolkit.OHS.Local.AppService
{
    public class DatabaseUpdateAppService : AppServiceBase
    {
        /// <summary>
        /// Initializes the database update application service.
        /// </summary>
        /// <param name="serviceProvider">The dependency provider used by the base service.</param>
        public DatabaseUpdateAppService(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        /// <summary>
        /// Reports applied and pending EF Core migrations without applying them.
        /// </summary>
        /// <returns>A string response containing migration status and guidance.</returns>
        [FunctionRender(typeof(DatabaseToolkitResource), "Function.Database.CheckUpdate.Name", "Function.Database.CheckUpdate.Description", typeof(Register))]
        public async Task<StringAppResponse> ShowDatabaseConfiguration(/*BaseAppRequest request*/)
        {
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                logger.Append("开始获取 ISenparcEntities 对象");
                var senparcEntities = ServiceProvider.GetService(typeof(ISenparcEntitiesDbContext)) as SenparcEntitiesBase;
                logger.Append("获取 ISenparcEntities 对象成功");
                logger.Append("开始检测未安装版本");
                var pendingMigrations = await senparcEntities.Database.GetPendingMigrationsAsync();

                var oldMigrations = await senparcEntities.Database.GetAppliedMigrationsAsync();
                foreach (var item in oldMigrations)
                {
                    response.Data = logger.Append("检测到当前已安装更新：" + item);
                }

                if (pendingMigrations.Count() == 0)
                {
                    response.Data = logger.Append("未检测到官方 NCF 框架更新。");
                }
                else
                {
                    foreach (var item in pendingMigrations)
                    {
                        logger.Append("检测到未安装的新版本：" + item);
                    }
                    response.Data = logger.Append($"检测到 {pendingMigrations.Count()} 个新版本，请使用“Merge EF Core”方法进行更新！");
                }
                return response.Data;
            });
        }

        [FunctionRender(typeof(DatabaseToolkitResource), "Function.Database.Merge.Name", "Function.Database.Merge.Description", typeof(Register))]
        /// <summary>
        /// Resets migration state and applies pending database migrations immediately.
        /// </summary>
        /// <returns>A string response containing migration progress.</returns>
        public async Task<StringAppResponse> UpdateDatabase()
        {
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                logger.Append("开始获取 ISenparcEntities 对象");
                ISenparcEntitiesDbContext senparcEntities = ServiceProvider.GetService(typeof(ISenparcEntitiesDbContext)) as ISenparcEntitiesDbContext;
                logger.Append("获取 ISenparcEntities 对象成功");
                logger.Append("开始重新标记 Merge 状态");
                senparcEntities.ResetMigrate();
                logger.Append("开始执行 Migrate()");
                senparcEntities.Migrate();
                logger.Append("执行 Migrate() 结束，操作完成");
                return logger.Append("操作完成，立即生效。");
            });
        }
    }
}
