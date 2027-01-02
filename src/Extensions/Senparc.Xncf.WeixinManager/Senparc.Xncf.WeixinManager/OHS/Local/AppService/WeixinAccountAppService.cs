/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinAccountAppService.cs
    File description: Function-rendered Weixin account inventory.

    Created by: Senparc - 20261228

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.Authorization;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.XncfBase.FunctionRenders;
using Senparc.Xncf.AreaBase.Admin.Filters;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.OHS.Local.AppService;

[ApiAuthorize(NcfAuthorizationPolicyNames.AdminOnly)]
public sealed class WeixinAccountAppService : AppServiceBase
{
    private readonly MpAccountService _mpAccountService;
    private readonly WeixinPlatformAccountService _platformAccountService;
    private readonly WeixinOpenPlatformAuthorizerService _authorizerService;

    public WeixinAccountAppService(
        IServiceProvider serviceProvider,
        MpAccountService mpAccountService,
        WeixinPlatformAccountService platformAccountService,
        WeixinOpenPlatformAuthorizerService authorizerService)
        : base(serviceProvider)
    {
        _mpAccountService = mpAccountService;
        _platformAccountService = platformAccountService;
        _authorizerService = authorizerService;
    }

    /// <summary>
    /// Lists all registered Weixin accounts and their non-secret application identifiers.
    /// </summary>
    /// <returns>A JSON response containing the registered account inventory.</returns>
    [FunctionRender(
        typeof(WeixinManagerResource),
        "AdminChat.Function.GetWeixinAccounts",
        "AdminChat.Function.GetWeixinAccountsDescription",
        typeof(Register))]
    public Task<StringAppResponse> GetWeixinAccounts()
    {
        return this.GetStringResponseAsync(async (_, _) =>
        {
            var items = new List<WeixinAccountListItem>();

            var mpAccounts = await _mpAccountService.GetFullListAsync(
                    z => !string.IsNullOrWhiteSpace(z.AppId),
                    z => z.Id,
                    OrderingType.Ascending)
                .ConfigureAwait(false);
            foreach (var account in mpAccounts)
            {
                AddItem(items, account.Name, account.AppId, "OfficialAccount", account.Id,
                    account.Enabled, nameof(MpAccount));
            }

            var platformAccounts = await _platformAccountService.GetFullListAsync(
                    z => true,
                    z => z.Id,
                    OrderingType.Ascending)
                .ConfigureAwait(false);
            foreach (var account in platformAccounts)
            {
                AddItem(items, account.Name, account.WeixinAppId, "OfficialAccount", account.Id,
                    account.Enabled, nameof(WeixinPlatformAccount));
                AddItem(items, account.Name, account.WxOpenAppId, "MiniProgram", account.Id,
                    account.Enabled, nameof(WeixinPlatformAccount));
                AddItem(items, account.Name, account.WeixinCorpId, "WorkWeixin", account.Id,
                    account.Enabled, nameof(WeixinPlatformAccount));
                AddItem(items, account.Name, account.TenPayV3AppId, "Payment", account.Id,
                    account.Enabled, nameof(WeixinPlatformAccount));
                AddItem(items, account.Name, account.TenPayV3SubAppId, "Payment", account.Id,
                    account.Enabled, nameof(WeixinPlatformAccount));
                AddItem(items, account.Name, account.ComponentAppId, "OpenPlatform", account.Id,
                    account.Enabled, nameof(WeixinPlatformAccount));
            }

            var authorizers = await _authorizerService.GetFullListAsync(
                    z => true,
                    z => z.Id,
                    OrderingType.Ascending)
                .ConfigureAwait(false);
            foreach (var authorizer in authorizers)
            {
                AddItem(
                    items,
                    string.IsNullOrWhiteSpace(authorizer.NickName)
                        ? authorizer.PrincipalName
                        : authorizer.NickName,
                    authorizer.AuthorizerAppId,
                    "OpenPlatformAuthorizedApp",
                    authorizer.Id,
                    authorizer.Enabled,
                    nameof(WeixinOpenPlatformAuthorizer));
            }

            var distinctItems = items
                .GroupBy(z => z.AppId, StringComparer.OrdinalIgnoreCase)
                .Select(z => z.First())
                .ToArray();

            return JsonSerializer.Serialize(new
            {
                Total = distinctItems.Length,
                Items = distinctItems
            });
        });
    }

    private static void AddItem(
        ICollection<WeixinAccountListItem> items,
        string name,
        string appId,
        string platform,
        int accountId,
        bool enabled,
        string source)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            return;
        }

        var normalizedAppId = appId.Trim();
        items.Add(new WeixinAccountListItem(
            string.IsNullOrWhiteSpace(name) ? normalizedAppId : name.Trim(),
            normalizedAppId,
            platform,
            accountId,
            enabled,
            source));
    }

    private sealed record WeixinAccountListItem(
        string Name,
        string AppId,
        string Platform,
        int AccountId,
        bool Enabled,
        string Source);
}
