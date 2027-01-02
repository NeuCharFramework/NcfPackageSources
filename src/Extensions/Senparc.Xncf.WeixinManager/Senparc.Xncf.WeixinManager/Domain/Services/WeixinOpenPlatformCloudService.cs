/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc
    File name: WeixinOpenPlatformCloudService.cs
    File description: Read-only, audited Open Platform CloudBase and Cloud Run queries.
    Created by: Senparc - 20261231

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Add read-only Open Platform CloudBase and Cloud Run queries.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.Open.ComponentAPIs;
using Senparc.Weixin.Open.WxaAPIs;
using Senparc.Weixin.Open.WxaAPIs.CloudBase;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Services.OpenPlatform;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services;

public sealed record OpenPlatformCloudQuery(int AccountId, int AuthorizerId, string Operation,
    string Env = null, string Name = null);

public sealed record OpenPlatformCloudOperation(string Name, bool NeedsEnv = false, bool NeedsName = false);

public sealed record WeixinOpenPlatformCloudContext(
    int AccountId, int AuthorizerId, string AuthorizerAppId,
    string AuthorizerAccessToken, string ComponentAccessToken);

public interface IWeixinOpenPlatformCloudAccountProvider
{
    Task<WeixinOpenPlatformCloudContext> GetAsync(int accountId, int authorizerId);
}

public interface IWeixinOpenPlatformCloudClient
{
    Task<MpCommerceResult> QueryAsync(WeixinOpenPlatformCloudContext context, OpenPlatformCloudQuery query);
}

public sealed class WeixinOpenPlatformCloudService(
    IWeixinOpenPlatformCloudAccountProvider accounts,
    IWeixinOpenPlatformCloudClient client,
    IWeixinSemanticAuditSink audit)
{
    public static IReadOnlyList<OpenPlatformCloudOperation> Operations { get; } =
    [
        new("Environments"),
        new("EnvInfo", NeedsEnv: true),
        new("Functions", NeedsEnv: true),
        new("FunctionConfig", NeedsEnv: true, NeedsName: true),
        new("Collections", NeedsEnv: true),
        new("Callback"),
        new("PayList"),
        new("MobileConfig")
    ];

    public async Task<MpCommerceResult> QueryAsync(OpenPlatformCloudQuery query, string operatorName)
    {
        var operation = Operations.FirstOrDefault(x => x.Name == query?.Operation);
        var accountId = query?.AccountId ?? 0;
        MpCommerceResult result;
        try
        {
            if (string.IsNullOrWhiteSpace(operatorName))
                result = new(null, "DENIED");
            else if (operation == null || accountId <= 0 || query.AuthorizerId <= 0 ||
                (operation.NeedsEnv && !Valid(query.Env)) ||
                (operation.NeedsName && !Valid(query.Name)) ||
                (!operation.NeedsEnv && !string.IsNullOrEmpty(query.Env)) ||
                (!operation.NeedsName && !string.IsNullOrEmpty(query.Name)))
                result = new(null, "INVALID");
            else
            {
                var context = await accounts.GetAsync(accountId, query.AuthorizerId).ConfigureAwait(false);
                if (context == null || context.AccountId != accountId || context.AuthorizerId != query.AuthorizerId
                    || string.IsNullOrWhiteSpace(context.AuthorizerAccessToken))
                    result = new(null, "UNAVAILABLE");
                else
                    result = await client.QueryAsync(context, query).ConfigureAwait(false);
            }
        }
        catch (Exception)
        {
            result = new(null, "SDK_ERROR");
        }

        await audit.RecordAsync(accountId, PlatformType.Open, operatorName,
            "open-platform.cloud." + (operation?.Name ?? "invalid"), result.ErrorCode == null,
            "read-only", result.ErrorCode).ConfigureAwait(false);
        return result;
    }

    private static bool Valid(string value)
        => !string.IsNullOrEmpty(value) && value.Length <= 128
           && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');
}

public sealed class WeixinOpenPlatformCloudAccountProvider : IWeixinOpenPlatformCloudAccountProvider
{
    private readonly WeixinPlatformAccountService _accounts;
    private readonly WeixinOpenPlatformAuthorizerService _authorizers;
    private readonly WeixinOpenPlatformService _openPlatform;

    public WeixinOpenPlatformCloudAccountProvider(
        WeixinPlatformAccountService accounts,
        WeixinOpenPlatformAuthorizerService authorizers,
        WeixinOpenPlatformService openPlatform)
    {
        _accounts = accounts;
        _authorizers = authorizers;
        _openPlatform = openPlatform;
    }

    public async Task<WeixinOpenPlatformCloudContext> GetAsync(int accountId, int authorizerId)
    {
        var account = await _accounts.GetObjectAsync(
            z => z.Id == accountId && z.PlatformType == PlatformType.Open && z.Enabled)
            .ConfigureAwait(false);
        if (account == null) return null;

        var authorizer = await _authorizers.GetByIdAsync(account.Id, authorizerId).ConfigureAwait(false);
        if (authorizer == null) return null;

        var accessToken = _authorizers.Unprotect(authorizer.AuthorizerAccessTokenProtected);
        if (WeixinOpenPlatformValidation.ShouldRefreshAccessToken(accessToken, authorizer.AccessTokenExpiresAt))
        {
            await _openPlatform.RefreshAuthorizerAsync(account.Id, authorizer.Id, "cloud-query")
                .ConfigureAwait(false);
            authorizer = await _authorizers.GetByIdAsync(account.Id, authorizer.Id).ConfigureAwait(false);
            accessToken = _authorizers.Unprotect(authorizer?.AuthorizerAccessTokenProtected);
        }

        var secret = _accounts.Unprotect(account.ComponentSecretProtected);
        var ticket = _accounts.Unprotect(account.ComponentVerifyTicketProtected);
        string componentToken = null;
        if (!string.IsNullOrWhiteSpace(account.ComponentAppId) && !string.IsNullOrWhiteSpace(secret)
            && !string.IsNullOrWhiteSpace(ticket))
        {
            var token = await ComponentApi.GetComponentAccessTokenAsync(
                account.ComponentAppId, secret, ticket).ConfigureAwait(false);
            componentToken = token?.component_access_token;
        }

        if (string.IsNullOrWhiteSpace(accessToken)) return null;
        return new(account.Id, authorizer.Id, authorizer.AuthorizerAppId, accessToken, componentToken);
    }
}

public sealed class WeixinOpenPlatformCloudClient : IWeixinOpenPlatformCloudClient
{
    private const int Timeout = 30000;

    public async Task<MpCommerceResult> QueryAsync(WeixinOpenPlatformCloudContext context, OpenPlatformCloudQuery query)
    {
        var token = context.AuthorizerAccessToken;
        switch (query.Operation)
        {
            case "Environments":
                if (string.IsNullOrWhiteSpace(context.ComponentAccessToken))
                    return new(null, "UNAVAILABLE");
                return Project(await CloudRunApi.GetWxCloudBaseRunEnvsAsync(context.ComponentAccessToken, Timeout),
                    r => new
                    {
                        count = r.info_list?.Count ?? 0,
                        environments = r.info_list?.Select(x => new { x.env, x.alias, x.status }).ToArray()
                    });
            case "EnvInfo":
                return Project(await CloudBaseApi.GetEnvInfoAsync(token, query.Env, Timeout),
                    r => new
                    {
                        environments = r.info_list?.Select(x => new { x.env, x.alias, x.status, x.package_name }).ToArray()
                    });
            case "Functions":
                return Project(await CloudBaseApi.GetFunctionListAsync(token, new CloudBaseFunctionListRequest
                {
                    env = query.Env,
                    limit = 20,
                    offset = 0
                }, Timeout), r => FunctionSummary(r));
            case "FunctionConfig":
                return Project(await CloudBaseApi.GetFunctionConfigAsync(token, new CloudBaseFunctionConfigRequest
                {
                    env = query.Env,
                    function_name = query.Name
                }, Timeout), r => new { hasConfig = !string.IsNullOrEmpty(r.config), length = r.config?.Length ?? 0 });
            case "Collections":
                return Project(await CloudBaseApi.GetDatabaseCollectionAsync(token, new CloudBaseCollectionListRequest
                {
                    env = query.Env,
                    limit = 20,
                    offset = 0
                }, Timeout), r => new
                {
                    collections = r.collections?.Select(x => new { x.name, x.count, x.size }).ToArray()
                });
            case "Callback":
                return Project(await CloudBaseApi.GetCallBackConfigAsync(token, Timeout),
                    r => new { configured = r.data != null });
            case "PayList":
                return Project(await CloudBaseApi.GetWechatPayListAsync(token, Timeout),
                    r => new { count = r.list?.Count ?? 0 });
            case "MobileConfig":
                return Project(await CloudBaseApi.CheckMobileConfigAsync(token, null, Timeout),
                    r => new { r.has_mobile });
            default:
                throw new ArgumentOutOfRangeException(nameof(query));
        }
    }

    private static object FunctionSummary(object response)
    {
        var json = Newtonsoft.Json.Linq.JObject.FromObject(response);
        var functions = json["functions"] as Newtonsoft.Json.Linq.JArray
            ?? json["function_list"] as Newtonsoft.Json.Linq.JArray;
        return new
        {
            count = functions?.Count ?? json.Value<int?>("total_count") ?? 0,
            names = functions?.Select(x => x.Value<string>("name") ?? x.Value<string>("function_name"))
                .Where(x => !string.IsNullOrEmpty(x)).Take(20).ToArray()
        };
    }

    private static MpCommerceResult Project<T>(T response, Func<T, object> project) where T : WxJsonResult
    {
        if (response == null) return new(null, "EMPTY");
        if (response.ErrorCodeValue != 0) return new(null, response.ErrorCodeValue.ToString());
        var summary = project(response);
        return new(summary, summary == null ? "EMPTY" : null);
    }
}
