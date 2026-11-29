/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FileTemplateAppService.cs
    File description: FileTemplateAppService related implementation

    Created by: Senparc - 20250710

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20260804
    Change description: v0.5.0-preview5 Updated module behavior and related support.

    Modified by: Senparc - 20260813
    Change description: v0.6.0-preview1 Updated module behavior and related support.

    Modified by: Senparc - 20260915
    Change description: v0.7.0 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.8.5 Localized file management and upload surfaces

    Modified by: Senparc - 20261127
    Change description: v0.8.5.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Senparc.CO2NET;
using Senparc.CO2NET.WebApi;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Utility;
using Senparc.Xncf.FileManager.OHS.Local.PL;
using Senparc.Xncf.FileManager.OHS.Local.PL.Response;
using System;
using System.Threading.Tasks;
using Senparc.Xncf.FileManager.Domain;
using Senparc.Xncf.FileManager.Domain.Services;
using Senparc.Xncf.FileManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.FileManager.Domain.Models.DatabaseModel.Dto;
using System.Linq;
using Senparc.Ncf.Core.Authorization;
using Senparc.Xncf.AreaBase.Admin.Filters;


namespace Senparc.Xncf.FileManager.OHS.Local.AppService
{
    [ApiAuthorize(NcfAuthorizationPolicyNames.AdminOnly)]
    public class FileTemplateAppService : AppServiceBase
    {
        private readonly NcfFileService fileService;

        /// <summary>
        /// Initializes the administrative FileManager template service.
        /// </summary>
        /// <param name="serviceProvider">The dependency provider used by the base service.</param>
        /// <param name="fileService">The file service used for listing and deletion.</param>
        public FileTemplateAppService(IServiceProvider serviceProvider, NcfFileService fileService) : base(serviceProvider)
        {
            this.fileService = fileService;
        }

        // The sample endpoints below are retained as compatibility examples for
        // hosts that use the generated FileManager application-service surface.

        /// <summary>
        /// Returns the fixed sample status value through the API response pipeline.
        /// </summary>
        /// <returns>An application response containing <c>200</c>.</returns>
        [ApiBind]
        public async Task<AppResponseBase<int>> MyApi()
        {
            return await this.GetResponseAsync<int>(async (response, logger) =>
            {
                await Task.Delay(100);
                return 200;
            });
        }

        /// <summary>
        /// Exercises complex POST binding and custom exception/status handling.
        /// </summary>
        /// <param name="request">The request values included in the diagnostic exception.</param>
        /// <returns>A string application response produced by the response pipeline.</returns>
        /// <exception cref="NcfExceptionBase">Intentionally thrown to exercise exception handling.</exception>
        [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
        public async Task<StringAppResponse> MyCustomApi(Api_MyCustomApiRequest request)
        {
            //StringAppResponse is a shorthand for AppResponseBase<string>
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                throw new NcfExceptionBase($"抛出异常测试，传输参数：{request.FirstName} {request.LastName}");
                response.StateCode = 100;
            },
            exceptionHandler: (ex, response, logger) =>
            {
                logger.Append($"正在处理异常，信息：{ex.Message}");
            },
            afterFunc: (response, logger) =>
            {
                if (response.Success != true)
                {
                    response.StateCode = 101;
                }
            });
        }

        /// <summary>
        /// Lists knowledge-base files with optional name filtering and paging.
        /// </summary>
        /// <param name="pageIndex">The requested page index.</param>
        /// <param name="pageSize">The requested page size.</param>
        /// <param name="filter">Optional file-name filter.</param>
        /// <returns>An application response containing the mapped file page.</returns>
        [ApiBind]
        public async Task<AppResponseBase<FileTemplate_GetListResponse>> GetList(int pageIndex = 0, int pageSize = 0, string filter = "")
        {
            return await this.GetResponseAsync<FileTemplate_GetListResponse>(async (response, logger) =>
            {
                var seh = new SenparcExpressionHelper<Senparc.Xncf.FileManager.Domain.Models.DatabaseModel.NcfFile>();
                seh.ValueCompare.AndAlso(true, _ => _.ResourceScope == NcfFileResourceScope.KnowledgeBase);
                seh.ValueCompare.AndAlso(!string.IsNullOrEmpty(filter), _ => _.FileName.Contains(filter));
                var where = seh.BuildWhereExpression();
                var list = await this.fileService.GetObjectListAsync(pageIndex, pageSize, where, z => z.Id, Ncf.Core.Enums.OrderingType.Descending);

                var listDto = new PagedList<NcfFileDto>(list
                    .Select(z =>
                    fileService.Mapping<NcfFileDto>(z)).ToList(),
                        list.PageIndex, list.PageCount, list.TotalCount, list.SkipCount);

                var result = new FileTemplate_GetListResponse()
                {
                    List = listDto,
                    TotalCount = listDto.TotalCount,
                    PageIndex = listDto.PageIndex
                };
                return result;
            }, exceptionHandler: (_, response, _) =>
            {
                response.ErrorMessage = "资料列表加载失败，请稍后重试。";
            });
        }

        /// <summary>
        /// Deletes one FileManager file identified by the request.
        /// </summary>
        /// <param name="request">The file identifier request.</param>
        /// <returns>An application response indicating whether deletion completed.</returns>
        [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
        public async Task<AppResponseBase<bool>> DeleteFile(DeleteFileRequest request)
        {
            return await this.GetResponseAsync<bool>(async (response, logger) =>
            {
                await fileService.DeleteFileAsync(request.Id);
                return true;
            });
        }
    }
}
