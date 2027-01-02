/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Media.cshtml.cs
    File description: Administrative WeCom permanent-media inventory page.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System.IO;
using Senparc.Ncf.Service;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.WorkWeixin
{
    public sealed class MediaModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinWorkMediaService _media;

        public WeixinPlatformAccountDto[] Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();
        public int AccountId { get; private set; }

        public MediaModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinWorkMediaService media) : base(xncfModuleService)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _media = media ?? throw new ArgumentNullException(nameof(media));
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
                .Where(z => z.PlatformType == PlatformType.Work && z.Enabled)
                .ToArray();
            AccountId = Accounts.Any(z => z.Id == accountId)
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnGetCountAjaxAsync(int accountId)
        {
            try
            {
                var result = await _media.CountAsync(
                    accountId, User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnGetListAjaxAsync(
            int accountId,
            string mediaType = "image",
            int page = 1,
            int pageSize = 20)
        {
            try
            {
                var result = await _media.ListAsync(
                    accountId,
                    mediaType,
                    page,
                    pageSize,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostUploadAjaxAsync(
            [FromForm] int accountId, [FromForm] string mediaType, [FromForm] IFormFile file)
        {
            if (accountId <= 0 || file == null || !WeixinWorkMediaService.AcceptsUpload(mediaType, file.FileName, file.Length))
            {
                return Ok(new { }, false, WeixinManagerResource.Get("Work.FileHint", "Check file format and size."));
            }

            var directory = Directory.CreateTempSubdirectory("ncf-work-");
            var path = Path.Combine(directory.FullName, "upload" + Path.GetExtension(file.FileName).ToLowerInvariant());
            try
            {
                await using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                    await file.CopyToAsync(stream, HttpContext.RequestAborted);
                var result = await _media.UploadAsync(accountId, mediaType, path, User?.Identity?.Name);
                return result.Success ? Ok(result) : Ok(new { }, false, result.ErrorMessage);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Senparc.CO2NET.Trace.SenparcTrace.BaseExceptionLog(ex);
                return Ok(new { }, false, WeixinManagerResource.Get("Media.UploadFailed", "Upload failed."));
            }
            finally
            {
                System.IO.File.Delete(path);
                directory.Delete();
            }
        }

        public async Task<IActionResult> OnPostDeleteAjaxAsync(
            [FromBody] DeleteRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "删除参数不完整。");
            }

            try
            {
                var result = await _media.DeleteAsync(
                    request.AccountId,
                    request.MediaId,
                    request.Confirmed,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public sealed class DeleteRequest
        {
            public int AccountId { get; set; }
            public string MediaId { get; set; }
            public bool Confirmed { get; set; }
        }
    }
}
