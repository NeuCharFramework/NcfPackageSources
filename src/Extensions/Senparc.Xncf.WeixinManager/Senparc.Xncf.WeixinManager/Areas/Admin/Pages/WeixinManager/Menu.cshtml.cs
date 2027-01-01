/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Menu.cshtml.cs
    File description: Handles Weixin custom menu administration requests.

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

    Modified by: Senparc - 20261222
    Change description: Ensure menu requests register the account and bind the returned menu payload.

    Modified by: Senparc - 20261223
    Change description: Add AJAX menu loading and fallback handling for current and conditional menus.

    Modified by: Senparc - 20261224
    Change description: Use the shared AJAX flow for menu load, save, and delete operations.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Weixin.Exceptions;
using Senparc.Weixin.MP;
using Senparc.Weixin.MP.CommonAPIs;
using Senparc.Weixin.MP.Containers;
using Senparc.Weixin.MP.Entities;
using Senparc.Weixin.MP.Entities.Menu;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager
{
    public class MenuModel : BaseAdminWeixinManagerModel
    {
        private readonly MpAccountService _accounts;
        private readonly WeixinMenuService _menuService;

        [BindProperty] public int AccountId { get; set; }
        [BindProperty] public string MenuJson { get; set; }
        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public string Error { get; private set; }
        public string Message { get; private set; }

        public MenuModel(Lazy<XncfModuleService> xncfModuleService, MpAccountService accounts,
            WeixinMenuService menuService) : base(xncfModuleService)
        {
            _accounts = accounts;
            _menuService = menuService;
        }

        public async Task OnGetAsync(int accountId = 0) => await LoadAsync(accountId);

        public async Task<IActionResult> OnGetLoadAjaxAsync(int accountId)
        {
            try
            {
                var account = await _accounts.GetObjectAsync(z => z.Id == accountId);
                if (account == null)
                {
                    return Ok(new { button = Array.Empty<object>() }, false, "公众号配置不存在。");
                }

                await EnsureAccountRegisteredAsync(account);
                return Ok(GetMenuPayload(account.AppId));
            }
            catch (Exception ex)
            {
                return Ok(new { button = Array.Empty<object>() }, false, $"{ex.GetType().Name}: {ex.Message}");
            }
        }

        public async Task<IActionResult> OnPostSaveAjaxAsync([FromBody] MenuSaveRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { button = Array.Empty<object>() }, false, "公众号配置不存在。");
            }

            var account = await _accounts.GetObjectAsync(z => z.Id == request.AccountId);
            if (account == null)
            {
                return Ok(new { button = Array.Empty<object>() }, false, "公众号配置不存在。");
            }

            if (string.IsNullOrWhiteSpace(request.MenuJson))
            {
                return Ok(new { button = Array.Empty<object>() }, false, "请输入菜单 JSON。");
            }

            try
            {
                var draft = await _menuService.SaveDraftAsync(
                    request.AccountId, request.MenuJson, User?.Identity?.Name).ConfigureAwait(false);
                var published = await _menuService.PublishAsync(
                    request.AccountId, draft.Id, User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new { menuJson = published.MenuJson, version = published.VersionNo });
            }
            catch (Exception ex)
            {
                return Ok(new { button = Array.Empty<object>() }, false, $"{ex.GetType().Name}: {ex.Message}");
            }
        }

        public async Task<IActionResult> OnGetVersionsAjaxAsync(int accountId)
        {
            var versions = await _menuService.GetVersionsAsync(accountId).ConfigureAwait(false);
            return Ok(new
            {
                versions = versions.Select(z => new
                {
                    id = z.Id,
                    versionNo = z.VersionNo,
                    status = z.Status,
                    menuJson = z.MenuJson,
                    publishedAt = z.PublishedAt,
                    operatorName = z.OperatorName
                }).ToList()
            });
        }

        public async Task<IActionResult> OnPostSaveDraftAjaxAsync([FromBody] MenuSaveRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { version = 0 }, false, "公众号配置不存在。");
            }

            try
            {
                var version = await _menuService.SaveDraftAsync(
                    request.AccountId, request.MenuJson, User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new { version = version.VersionNo, versionId = version.Id });
            }
            catch (InvalidOperationException ex)
            {
                return Ok(new { version = 0 }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnGetConditionalMenusAjaxAsync(int accountId)
        {
            try
            {
                return Ok(new { items = await _menuService.GetConditionalMenusAsync(accountId).ConfigureAwait(false) });
            }
            catch (Exception ex)
            {
                return Ok(new { items = Array.Empty<object>() }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostCreateConditionalAjaxAsync([FromBody] ConditionalMenuRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { }, false, WeixinManagerResource.Get("Menu.ConditionalFailed", "Failed to create the personalized menu."));
            }

            try
            {
                var matchRule = WeixinConditionalMenuRules.RequireMatchRule(
                    request.TagId, request.Sex, request.Country, request.Province, request.City,
                    request.ClientPlatformType, request.Language);
                var menuId = await _menuService.CreateConditionalMenuAsync(
                    request.AccountId, request.MenuJson, matchRule, User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new { menuId });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostDeleteConditionalAjaxAsync([FromBody] ConditionalMenuRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { }, false, WeixinManagerResource.Get("Menu.ConditionalFailed", "Failed to delete the personalized menu."));
            }

            try
            {
                await _menuService.DeleteConditionalMenuAsync(
                    request.AccountId, request.MenuId, User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new { deleted = true });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnGetTryMatchAjaxAsync(int accountId, string userId)
        {
            try
            {
                return Ok(await _menuService.TryMatchMenuAsync(accountId, userId, User?.Identity?.Name)
                    .ConfigureAwait(false));
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostDeleteAjaxAsync([FromBody] MenuAccountRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { button = Array.Empty<object>() }, false, "公众号配置不存在。");
            }

            var account = await _accounts.GetObjectAsync(z => z.Id == request.AccountId);
            if (account == null)
            {
                return Ok(new { button = Array.Empty<object>() }, false, "公众号配置不存在。");
            }

            try
            {
                await EnsureAccountRegisteredAsync(account);
                var result = CommonApi.DeleteMenu(account.AppId);
                if (!string.Equals(result.errmsg, "ok", StringComparison.OrdinalIgnoreCase))
                {
                    return Ok(new { button = Array.Empty<object>() }, false, result.errmsg);
                }

                return Ok(new ButtonGroup());
            }
            catch (Exception ex)
            {
                return Ok(new { button = Array.Empty<object>() }, false, $"{ex.GetType().Name}: {ex.Message}");
            }
        }

        public async Task<IActionResult> OnPostLoadAsync()
        {
            await LoadAsync(AccountId);
            var account = await _accounts.GetObjectAsync(z => z.Id == AccountId);
            if (account == null) { Error = "公众号配置不存在。"; return Page(); }
            try
            {
                await EnsureAccountRegisteredAsync(account);
                MenuJson = JsonConvert.SerializeObject(GetMenuPayload(account.AppId), Formatting.Indented);
            }
            catch (Exception ex)
            {
                Error = $"{ex.GetType().Name}: {ex.Message}";
            }
            return Page();
        }

        public async Task<IActionResult> OnPostSaveAsync()
        {
            await LoadAsync(AccountId);
            var account = await _accounts.GetObjectAsync(z => z.Id == AccountId);
            if (account == null) { Error = "公众号配置不存在。"; return Page(); }
            if (string.IsNullOrWhiteSpace(MenuJson)) { Error = "请输入菜单 JSON。"; return Page(); }
            try
            {
                await EnsureAccountRegisteredAsync(account);
                var menu = JsonConvert.DeserializeObject<object>(MenuJson);
                var result = CommonApi.CreateMenu(account.AppId, menu);
                if (string.Equals(result.errmsg, "ok", StringComparison.OrdinalIgnoreCase))
                {
                    Message = "菜单发布成功。";
                }
                else
                {
                    Error = result.errmsg;
                }
            }
            catch (Exception ex)
            {
                Error = $"{ex.GetType().Name}: {ex.Message}";
            }
            return Page();
        }

        public async Task<IActionResult> OnPostDeleteAsync()
        {
            await LoadAsync(AccountId);
            var account = await _accounts.GetObjectAsync(z => z.Id == AccountId);
            if (account == null) { Error = "公众号配置不存在。"; return Page(); }
            try
            {
                await EnsureAccountRegisteredAsync(account);
                var result = CommonApi.DeleteMenu(account.AppId);
                if (string.Equals(result.errmsg, "ok", StringComparison.OrdinalIgnoreCase))
                {
                    Message = "菜单删除成功。";
                }
                else
                {
                    Error = result.errmsg;
                }
            }
            catch (Exception ex)
            {
                Error = $"{ex.GetType().Name}: {ex.Message}";
            }
            return Page();
        }

        private static object GetMenuPayload(string appId)
        {
            GetMenuResult menuResult = null;
            WeixinMenuException menuException = null;
            try
            {
                menuResult = CommonApi.GetMenu(appId);
            }
            catch (WeixinMenuException ex)
            {
                menuException = ex;
            }

            var menuError = menuResult != null
                && !string.IsNullOrWhiteSpace(menuResult.errmsg)
                && !string.Equals(menuResult.errmsg, "ok", StringComparison.OrdinalIgnoreCase)
                ? menuResult.errmsg
                : null;

            if (menuResult?.menu?.button?.Count > 0)
            {
                return ConvertButtonGroup(menuResult.menu);
            }

            var conditionalMenu = menuResult?.conditionalmenu?
                .FirstOrDefault(z => z.button != null && z.button.Count > 0);
            if (conditionalMenu != null)
            {
                return ConvertButtonGroup(conditionalMenu);
            }

            try
            {
                var currentMenuResult = CommonApi.GetCurrentSelfMenuInfo(appId);
                if (currentMenuResult != null
                    && !string.IsNullOrWhiteSpace(currentMenuResult.errmsg)
                    && !string.Equals(currentMenuResult.errmsg, "ok", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(currentMenuResult.errmsg);
                }

                if (currentMenuResult?.selfmenu_info?.button?.Count > 0)
                {
                    return ConvertSelfMenu(currentMenuResult.selfmenu_info);
                }
            }
            catch (Exception) when (menuException != null)
            {
                throw menuException;
            }

            if (!string.IsNullOrWhiteSpace(menuError))
            {
                throw new InvalidOperationException(menuError);
            }

            if (menuException != null)
            {
                throw menuException;
            }

            return menuResult?.menu ?? new ButtonGroup();
        }

        private static MenuPayload ConvertSelfMenu(SelfMenuFull_ButtonGroup menu)
        {
            return new MenuPayload
            {
                button = menu.button?.Select(z => ConvertSelfMenuButton(z)).ToList() ?? new List<MenuButtonPayload>()
            };
        }

        private static MenuPayload ConvertButtonGroup(ButtonGroupBase menu)
        {
            return new MenuPayload
            {
                button = menu.button?.Select(ConvertSdkButton).ToList() ?? new List<MenuButtonPayload>()
            };
        }

        private static MenuButtonPayload ConvertSdkButton(BaseButton button)
            => ConvertSdkButton(JObject.FromObject(button));

        private static MenuButtonPayload ConvertSdkButton(JObject json)
        {
            return new MenuButtonPayload
            {
                type = GetString(json, "type")?.ToLowerInvariant(),
                key = GetString(json, "key"),
                name = GetString(json, "name"),
                url = GetString(json, "url"),
                appid = GetString(json, "appid"),
                pagepath = GetString(json, "pagepath"),
                media_id = GetString(json, "media_id"),
                article_id = GetString(json, "article_id"),
                sub_button = (json["sub_button"] as JArray)?.OfType<JObject>()
                    .Select(z => ConvertSdkButton(z)).ToList() ?? new List<MenuButtonPayload>()
            };
        }

        private static string GetString(JObject value, string propertyName)
            => value[propertyName]?.Value<string>();

        private static MenuButtonPayload ConvertSelfMenuButton(SelfMenuFull_RootButton button)
        {
            return new MenuButtonPayload
            {
                type = button.type,
                key = button.key,
                name = button.name,
                url = button.url,
                appid = button.appid,
                pagepath = button.pagepath,
                media_id = button.media_id,
                article_id = button.article_id,
                sub_button = button.sub_button?.list?.Select(z => ConvertSelfMenuButton(z)).ToList()
                    ?? new List<MenuButtonPayload>()
            };
        }

        private static MenuButtonPayload ConvertSelfMenuButton(MenuFull_RootButton button)
        {
            return new MenuButtonPayload
            {
                type = button.type,
                key = button.key,
                name = button.name,
                url = button.url,
                appid = button.appid,
                pagepath = button.pagepath,
                media_id = button.media_id,
                article_id = button.article_id,
                sub_button = button.sub_button?.Select(z => ConvertSelfMenuButton(z)).ToList()
                    ?? new List<MenuButtonPayload>()
            };
        }

        private async Task EnsureAccountRegisteredAsync(MpAccount account)
        {
            if (!await AccessTokenContainer.CheckRegisteredAsync(account.AppId).ConfigureAwait(false))
            {
                await _accounts.RegisterAccessTokenAsync(account).ConfigureAwait(false);
            }
        }

        private async Task LoadAsync(int accountId)
        {
            Accounts = await _accounts.GetObjectListAsync(0, 0, z => true, z => z.Id, OrderingType.Descending);
            if (AccountId == 0) AccountId = accountId > 0 ? accountId : (Accounts.Count > 0 ? Accounts[0].Id : 0);
        }

        private sealed class MenuPayload
        {
            public List<MenuButtonPayload> button { get; set; }
        }

        private sealed class MenuButtonPayload
        {
            public string type { get; set; }
            public string key { get; set; }
            public string name { get; set; }
            public string url { get; set; }
            public string appid { get; set; }
            public string pagepath { get; set; }
            public string media_id { get; set; }
            public string article_id { get; set; }
            public List<MenuButtonPayload> sub_button { get; set; }
        }

        public class MenuAccountRequest
        {
            public int AccountId { get; set; }
        }

        public class MenuSaveRequest : MenuAccountRequest
        {
            public string MenuJson { get; set; }
        }

        public sealed class ConditionalMenuRequest : MenuSaveRequest
        {
            public string MenuId { get; set; }
            public string TagId { get; set; }
            public string Sex { get; set; }
            public string Country { get; set; }
            public string Province { get; set; }
            public string City { get; set; }
            public string ClientPlatformType { get; set; }
            public string Language { get; set; }
        }
    }
}
