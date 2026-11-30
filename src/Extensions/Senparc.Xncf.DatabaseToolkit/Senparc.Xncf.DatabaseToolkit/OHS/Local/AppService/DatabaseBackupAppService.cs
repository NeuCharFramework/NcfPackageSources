/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: DatabaseBackupAppService.cs
    File description: DatabaseBackupAppService related implementation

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
using Senparc.CO2NET;
using Senparc.CO2NET.Extensions;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.Models;
using Senparc.Xncf.DatabaseToolkit.Domain.Services;
using Senparc.Xncf.DatabaseToolkit.OHS.Local.PL;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.DatabaseToolkit.OHS.Local.AppService
{
    public class DatabaseBackupAppService : AppServiceBase
    {
        private readonly DbConfigQueryService _dbConfigQueryService;

        /// <summary>
        /// Initializes database backup operations.
        /// </summary>
        /// <param name="serviceProvider">The dependency provider used by the base service.</param>
        /// <param name="dbConfigQueryService">The service used to read backup configuration.</param>
        public DatabaseBackupAppService(IServiceProvider serviceProvider, DbConfigQueryService dbConfigQueryService) : base(serviceProvider)
        {
            this._dbConfigQueryService = dbConfigQueryService;
        }

        //[ApiBind("A","B",ApiRequestMethod = CO2NET.WebApi.ApiRequestMethod.Get)]
        [FunctionRender(typeof(DatabaseToolkitResource), "Function.Database.CheckBackup.Name", "Function.Database.CheckBackup.Description", typeof(Register))]
        /// <summary>
        /// Returns whether automatic database backup is enabled.
        /// </summary>
        /// <returns>An application response containing the enabled state.</returns>
        public async Task<DatabaseAutoBackup_IsAutoBackupResponse> IsAutoBackup()
        {
            return await this.GetResponseAsync<DatabaseAutoBackup_IsAutoBackupResponse, bool>(async (response, logger) =>
                {
                    return await _dbConfigQueryService.IsAutoBackup();
                });
        }

        #region Legacy section

        [FunctionRender(typeof(DatabaseToolkitResource), "Function.Database.Backup.Name", "Function.Database.Backup.Description", typeof(Register))]
        /// <summary>
        /// Creates a database backup, optionally preserving or validating an existing file.
        /// </summary>
        /// <param name="request">The backup path and requested backup options.</param>
        /// <returns>A string response containing backup progress and result.</returns>
        public async Task<StringAppResponse> Backup(DatabaseBackup_BackupRequest request)
        {
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                try
                {
                    var path = request.Path;
                    var options = request.Options ?? Array.Empty<string>();

                    if (File.Exists(path))
                    {
                        var copyPath = path + ".last.bak";
                        if (options.Contains($"{(int)BackupDatabaseOptions.如果文件存在则不覆盖}"))
                        {
                            logger.Append("检测到同名文件，停止覆盖。地址：" + copyPath);
                            return response.Data = logger.Append("检测到同名文件，停止覆盖！");
                        }

                        logger.Append("检测到同名文件，已经移动到（并覆盖）：" + copyPath);
                        File.Delete(copyPath);
                        File.Move(path, copyPath);
                    }

                    logger.Append("开始获取 ISenparcEntities 对象");
                    var senparcEntities = ServiceProvider.GetService(typeof(ISenparcEntitiesDbContext)) as SenparcEntitiesBase;
                    logger.Append("获取 ISenparcEntities 对象成功");

                    var currentDatabaseConfiguration = DatabaseConfigurationFactory.Instance.Current;
                    var backupSql = currentDatabaseConfiguration.GetBackupDatabaseSql(senparcEntities.Database.GetDbConnection(), path);
                    if (backupSql.IsNullOrEmpty())
                    {
                        logger.Append($"{currentDatabaseConfiguration.GetType().Name} 内部已处理，无需单独执行 SQL");
                    }
                    else
                    {
                        logger.Append("准备执行 SQL：" + backupSql);
                        int affectRows = senparcEntities.Database.ExecuteSqlRaw(backupSql);
                        logger.Append("执行完毕，备份结束。affectRows：" + affectRows);
                    }

                    if (options.Contains($"{(int)BackupDatabaseOptions.校验备份成功}"))
                    {
                        logger.Append("检查备份文件：" + path);
                        if (File.Exists(path))
                        {
                            var modifyTime = File.GetLastWriteTimeUtc(path);
                            if ((SystemTime.UtcDateTime - modifyTime).TotalSeconds < 5/*Legacy comment translated to English.*/)
                            {
                                logger.Append("检查通过，备份成功！最后修改时间：" + modifyTime.ToString());
                                response.Data = "检查通过，备份成功！";
                            }
                            else
                            {
                                response.Data = logger.Append($"文件存在，但修改时间不符，可能未备份成功，请检查文件！文件最后修改时间：{modifyTime.ToString()}");
                            }
                        }
                        else
                        {
                            response.Data = logger.Append($"备份文件未生成，备份失败！");
                        }
                    }
                    else
                    {
                        response.Data = "备份完成！";
                    }
                    return null;
                }
                catch (Exception ex)
                {
                    throw;
                }
            },
            exceptionHandler: (ex, response, logger) =>
            {
                logger.Append(ex.Message);
                logger.Append(ex.StackTrace);
            },
            saveLogAfterFinished: true,
            saveLogName: "数据库备份");
        }

        #endregion


        [FunctionRender(typeof(DatabaseToolkitResource), "Function.Database.ExportSql.Name", "Function.Database.ExportSql.Description", typeof(Register))]
        /// <summary>
        /// Generates the database creation SQL and records it in the response log.
        /// </summary>
        /// <returns>A string response directing the caller to the generated SQL log.</returns>
        public async Task<StringAppResponse> ExportSQL()
        {
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                logger.Append("开始获取 ISenparcEntities 对象");
                var senparcEntities = ServiceProvider.GetService(typeof(ISenparcEntitiesDbContext)) as SenparcEntitiesBase;
                logger.Append("获取 ISenparcEntities 对象成功");
                logger.Append("开始生成 SQL ");
                var sql = senparcEntities.Database.GenerateCreateScript();
                logger.Append("SQL 已生成：");
                logger.Append($"============ NCF Database {SystemTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}  ============");
                logger.Append("\r\n\r\n" + sql + "\r\n\r\n");
                logger.Append($"============ NCF Database {SystemTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}  ============");
                return logger.Append("SQL 已生成，请下载日志文件！");
            });
        }
    }
}
