/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinMenuService.cs
    File description: Versioned official-account menu workflow service.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261224
    Change description: Normalize menu payloads before validation and Weixin publication.

    Modified by: Senparc - 20261224
    Change description: Align menu-name validation with Weixin byte and Han-character limits.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Newtonsoft.Json.Linq;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed class WeixinMenuService
    {
        private readonly MpAccountService _accounts;
        private readonly ServiceBase<WeixinMenuVersion> _versions;
        private readonly WeixinAuditLogService _audit;
        private readonly WeixinOfficialAccountGateway _gateway;

        public WeixinMenuService(
            MpAccountService accounts,
            ServiceBase<WeixinMenuVersion> versions,
            WeixinAuditLogService audit,
            WeixinOfficialAccountGateway gateway)
        {
            _accounts = accounts;
            _versions = versions;
            _audit = audit;
            _gateway = gateway;
        }

        public async Task<WeixinMenuVersion> SaveDraftAsync(int accountId, string menuJson, string operatorName)
        {
            menuJson = NormalizeMenuJson(menuJson);
            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            EnsureAccount(account);
            var latest = (await _versions.GetFullListAsync(z => z.MpAccountId == accountId,
                z => z.VersionNo, OrderingType.Descending).ConfigureAwait(false)).FirstOrDefault();
            var version = new WeixinMenuVersion(accountId, (latest?.VersionNo ?? 0) + 1, menuJson, operatorName);
            await _versions.SaveObjectAsync(version).ConfigureAwait(false);
            await _audit.RecordAsync(accountId, PlatformType.MP, operatorName,
                "menu.draft.save", true, $"version:{version.VersionNo}").ConfigureAwait(false);
            return version;
        }

        public async Task<IReadOnlyList<WeixinConditionalMenuItem>> GetConditionalMenusAsync(int accountId)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            return await _gateway.GetConditionalMenusAsync(account).ConfigureAwait(false);
        }

        public async Task<string> CreateConditionalMenuAsync(
            int accountId,
            string menuJson,
            WeixinConditionalMenuMatchRule matchRule,
            string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var normalized = NormalizeMenuJson(menuJson);
            var result = await _gateway.CreateConditionalMenuAsync(
                    account, Newtonsoft.Json.Linq.JObject.Parse(normalized), matchRule)
                .ConfigureAwait(false);
            await _audit.RecordAsync(accountId, PlatformType.MP, operatorName,
                "menu.conditional.create", result.Success, result.Value, result.ErrorCode).ConfigureAwait(false);
            if (!result.Success)
            {
                throw new InvalidOperationException(result.ErrorMessage ?? WeixinManagerResource.Get(
                    "Menu.ConditionalFailed", "Failed to create the personalized menu."));
            }

            return result.Value;
        }

        public async Task DeleteConditionalMenuAsync(int accountId, string menuId, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.DeleteConditionalMenuAsync(account, menuId).ConfigureAwait(false);
            await _audit.RecordAsync(accountId, PlatformType.MP, operatorName,
                "menu.conditional.delete", result.Success, menuId, result.ErrorCode).ConfigureAwait(false);
            if (!result.Success)
            {
                throw new InvalidOperationException(result.ErrorMessage ?? WeixinManagerResource.Get(
                    "Menu.ConditionalFailed", "Failed to delete the personalized menu."));
            }
        }

        public async Task<object> TryMatchMenuAsync(int accountId, string userId, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.TryMatchMenuAsync(account, userId).ConfigureAwait(false);
            await _audit.RecordAsync(accountId, PlatformType.MP, operatorName,
                "menu.conditional.match", true, userId).ConfigureAwait(false);
            return result;
        }

        public async Task<IReadOnlyList<WeixinMenuVersion>> GetVersionsAsync(int accountId)
        {
            var versions = await _versions.GetFullListAsync(z => z.MpAccountId == accountId,
                z => z.VersionNo, OrderingType.Descending).ConfigureAwait(false);
            return versions.ToList();
        }

        public async Task<WeixinMenuVersion> PublishAsync(int accountId, int versionId, string operatorName)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            EnsureAccount(account);
            var version = await _versions.GetObjectAsync(z => z.Id == versionId && z.MpAccountId == accountId)
                .ConfigureAwait(false);
            if (version == null)
            {
                throw new InvalidOperationException("菜单版本不存在或不属于当前公众号。");
            }

            try
            {
                var menu = JObject.Parse(version.MenuJson);
                var result = await _gateway.CreateMenuAsync(account, menu).ConfigureAwait(false);
                if (!result.Success)
                {
                    version.MarkFailed(result.ErrorMessage ?? "微信菜单发布失败。");
                    await _versions.SaveObjectAsync(version).ConfigureAwait(false);
                    throw new InvalidOperationException(version.ErrorMessage);
                }

                version.MarkPublished();
                await _versions.SaveObjectAsync(version).ConfigureAwait(false);
                await _audit.RecordAsync(accountId, PlatformType.MP, operatorName,
                    "menu.publish", true, $"version:{version.VersionNo}").ConfigureAwait(false);
                return version;
            }
            catch (Exception ex)
            {
                version.MarkFailed(ex.Message);
                await _versions.SaveObjectAsync(version).ConfigureAwait(false);
                await _audit.RecordAsync(accountId, PlatformType.MP, operatorName,
                    "menu.publish", false, ex.GetType().Name).ConfigureAwait(false);
                throw;
            }
        }

        public static string NormalizeMenuJson(string menuJson)
        {
            if (string.IsNullOrWhiteSpace(menuJson))
            {
                throw new InvalidOperationException("请输入菜单内容。");
            }

            var root = JObject.Parse(menuJson);
            var buttons = root["button"] as JArray;
            if (buttons == null || buttons.Count > 3)
            {
                throw new InvalidOperationException("菜单最多包含 3 个一级菜单。");
            }

            var normalizedButtons = new JArray();
            foreach (var button in buttons.OfType<JObject>())
            {
                normalizedButtons.Add(NormalizeButton(button, true));
            }

            return new JObject
            {
                ["button"] = normalizedButtons
            }.ToString(Newtonsoft.Json.Formatting.None);
        }

        private static JObject NormalizeButton(JObject button, bool isRoot)
        {
            var name = RequiredValue(button, "name", "菜单名称");
            ValidateMenuName(name, isRoot);

            if (button["sub_button"] is JArray children && children.Count > 0)
            {
                if (!isRoot)
                {
                    throw new InvalidOperationException("二级菜单不能继续包含子菜单。");
                }
                if (children.Count > 5)
                {
                    throw new InvalidOperationException("每个一级菜单最多包含 5 个二级菜单。");
                }

                var normalizedChildren = new JArray();
                foreach (var child in children.OfType<JObject>())
                {
                    normalizedChildren.Add(NormalizeButton(child, false));
                }

                return new JObject
                {
                    ["name"] = name,
                    ["sub_button"] = normalizedChildren
                };
            }

            var type = RequiredValue(button, "type", "按钮类型").ToLowerInvariant();
            var normalized = new JObject
            {
                ["name"] = name,
                ["type"] = type
            };

            switch (type)
            {
                case "click":
                    normalized["key"] = RequiredValue(button, "key", "按钮 Key");
                    break;
                case "view":
                    normalized["url"] = RequiredValue(button, "url", "网页地址");
                    break;
                case "miniprogram":
                    normalized["url"] = RequiredValue(button, "url", "备用网页地址");
                    normalized["appid"] = RequiredValue(button, "appid", "小程序 AppId");
                    normalized["pagepath"] = RequiredValue(button, "pagepath", "小程序页面路径");
                    break;
                case "media_id":
                    normalized["media_id"] = RequiredValue(button, "media_id", "素材 media_id");
                    break;
                case "view_limited":
                case "article_view_limited":
                    normalized["media_id"] = FirstRequiredValue(button, "media_id", "article_id", "图文素材标识");
                    break;
                case "article_id":
                    normalized["article_id"] = RequiredValue(button, "article_id", "图文 article_id");
                    break;
                case "scancode_push":
                case "scancode_waitmsg":
                case "pic_sysphoto":
                case "pic_photo_or_album":
                case "pic_weixin":
                case "location_select":
                    normalized["key"] = RequiredValue(button, "key", "按钮 Key");
                    break;
                default:
                    CopyNonEmptyStringValues(button, normalized);
                    break;
            }

            return normalized;
        }

        private static void ValidateMenuName(string name, bool isRoot)
        {
            var maxBytes = isRoot ? 16 : 60;
            var maxHanCharacters = isRoot ? 4 : 8;
            var byteCount = Encoding.UTF8.GetByteCount(name);
            var hanCharacterCount = name.Count(IsHanCharacter);

            if (byteCount > maxBytes || hanCharacterCount > maxHanCharacters)
            {
                var level = isRoot ? "一级" : "二级";
                throw new InvalidOperationException(
                    $"{level}菜单名称不能超过 {maxBytes} 字节，且汉字不超过 {maxHanCharacters} 个。");
            }
        }

        private static bool IsHanCharacter(char value)
            => value is >= '\u3400' and <= '\u4DBF'
                or >= '\u4E00' and <= '\u9FFF'
                or >= '\uF900' and <= '\uFAFF';

        private static string RequiredValue(JObject button, string propertyName, string displayName)
        {
            var value = button[propertyName]?.Value<string>()?.Trim();
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"{displayName}不能为空。");
            }
            return value;
        }

        private static string FirstRequiredValue(JObject button, string firstPropertyName,
            string secondPropertyName, string displayName)
        {
            return !string.IsNullOrWhiteSpace(button[firstPropertyName]?.Value<string>())
                ? RequiredValue(button, firstPropertyName, displayName)
                : RequiredValue(button, secondPropertyName, displayName);
        }

        private static void CopyNonEmptyStringValues(JObject source, JObject target)
        {
            foreach (var property in source.Properties())
            {
                if (property.Name is "name" or "type" or "sub_button"
                    || property.Value.Type != JTokenType.String)
                {
                    continue;
                }

                var value = property.Value.Value<string>()?.Trim();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    target[property.Name] = value;
                }
            }
        }

        private async Task<MpAccount> RequireAccountAsync(int accountId)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            EnsureAccount(account);
            return account;
        }

        private static void EnsureAccount(MpAccount account)
        {
            if (account == null)
            {
                throw new InvalidOperationException("公众号配置不存在。");
            }
            if (!account.Enabled)
            {
                throw new InvalidOperationException("公众号已停用。");
            }
        }
    }
}
