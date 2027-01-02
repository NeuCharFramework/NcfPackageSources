'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { test } = require('node:test');
const vm = require('node:vm');

const pagePath = path.resolve(__dirname,
    '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager/OpenPlatform/Authorization.cshtml');
const page = fs.readFileSync(pagePath, 'utf8');
const script = page.match(/<script>\s*([\s\S]*?)<\/script>/)[1]
    .replace(/authorizers:\s*@Html\.Raw\([\s\S]*?\)\),\s*pageIndex:/,
        'authorizers: [], pageIndex:')
    .replace(/accounts: @Html\.Raw\([^\n]+\),/, 'accounts: [],')
    .replace(/@Model\.[A-Za-z]+/g, '1')
    .replace(/@Url\.Page\("Authorization"\)/g, '/Admin/WeixinManager/OpenPlatform/Authorization');

function harness(responder = async () => ({ data: { success: true, data: {} } })) {
    let options;
    const requests = [];
    const messages = [];
    const context = vm.createContext({
        Vue: function (value) { options = value; },
        service: {
            get(url, options) {
                requests.push({ method: 'get', url, options });
                return responder(url, options);
            },
            post(url, data, options) {
                requests.push({ method: 'post', url, data, options });
                return responder(url, data, options);
            }
        },
        ncfST: key => key,
        window: { location: { origin: 'https://admin.example' }, setTimeout() {} },
        navigator: { clipboard: { writeText: async () => {} } },
        console
    });
    vm.runInContext(script, context);
    const model = Object.assign(options.data, {
        $message: {
            error: text => messages.push({ type: 'error', text }),
            success: text => messages.push({ type: 'success', text })
        },
        $set(target, key, value) { target[key] = value; }
    });
    for (const [name, method] of Object.entries(options.methods)) {
        model[name] = method.bind(model);
    }
    return { model, requests, messages };
}

test('changing components discards pending authorization and ignores late pages', async () => {
    const pending = [];
    const h = harness(() => new Promise(resolve => pending.push(resolve)));
    h.model.authorizationCode = 'old-code';
    h.model.authorizationUrl = 'old-link';
    const oldPage = h.model.loadAuthorizers(1);
    h.model.accountId = 2;
    const newPage = h.model.changeAccount();
    assert.equal(h.model.authorizationCode, '');
    assert.equal(h.model.authorizationUrl, '');
    pending[1]({ data: { success: true, data: { items: [{ id: 22 }] } } });
    await newPage;
    pending[0]({ data: { success: true, data: { items: [{ id: 11 }] } } });
    await oldPage;
    assert.equal(h.model.authorizers[0].id, 22);
});

test('authorized-app page exposes bounded pagination and real per-app operations', () => {
    assert.match(page, /handler=AuthorizersAjax/);
    assert.match(page, /handler=AuthorizerInfoAjax/);
    assert.match(page, /handler=RefreshAuthorizerAjax/);
    assert.match(page, /page-sizes="\[10, 25, 50, 100\]"/);
    assert.match(page, /RevocationHint/);
    assert.doesNotMatch(page, /handler=RevokeAuthorizerAjax/);
    assert.doesNotMatch(page, /AuthorizerAccessTokenProtected|AuthorizerRefreshTokenProtected/);
});

test('authorized-app page requests the selected bounded page', async () => {
    const h = harness(async url => {
        assert.match(url, /handler=AuthorizersAjax/);
        return {
            data: {
                success: true,
                data: {
                    items: [{ id: 12, authorizerAppId: 'wx-app', nickName: 'Demo' }],
                    pageIndex: 2,
                    pageCount: 4,
                    totalCount: 88
                }
            }
        };
    });
    h.model.accountId = 7;
    h.model.pageSize = 25;
    await h.model.loadAuthorizers(2);
    assert.match(h.requests[0].url, /accountId=7/);
    assert.match(h.requests[0].url, /pageIndex=2/);
    assert.match(h.requests[0].url, /pageSize=25/);
    assert.equal(h.model.authorizers[0].authorizerAppId, 'wx-app');
    assert.equal(h.model.totalCount, 88);
    assert.equal(h.model.pageCount, 4);
});

test('info and token refresh handlers do not report success for failed responses', async () => {
    const h = harness(async () => ({
        data: { success: false, msg: 'remote operation failed' }
    }));
    const row = { id: 12, authorizerAppId: 'wx-app' };
    await h.model.getAuthorizerInfo(row);
    await h.model.refreshAuthorizer(row);
    assert.equal(h.messages.length, 2);
    assert.equal(h.messages[0].type, 'error');
    assert.equal(h.messages[1].type, 'error');
});

test('successful authorizer info refresh opens a token-safe detail view', async () => {
    const h = harness(async url => {
        assert.match(url, /handler=AuthorizerInfoAjax/);
        return {
            data: {
                success: true,
                data: {
                    id: 12,
                    authorizerAppId: 'wx-app',
                    nickName: 'Demo',
                    principalName: 'Demo Company',
                    accessTokenExpiresAt: '2026-12-27T14:00:00Z',
                    lastSyncedAt: '2026-12-27T13:45:00Z',
                    funcInfoJson: '{"funcscope_category":{"id":1}}'
                }
            }
        };
    });
    const row = { id: 12, authorizerAppId: 'wx-app' };
    await h.model.getAuthorizerInfo(row);
    assert.equal(h.model.infoVisible, true);
    assert.equal(h.model.detailAuthorizer.principalName, 'Demo Company');
    assert.equal(h.model.detailAuthorizer.funcInfoJson, '{"funcscope_category":{"id":1}}');
    assert.equal(h.model.detailAuthorizer.authorizerAccessToken, undefined);
    assert.equal(h.model.detailAuthorizer.authorizerRefreshToken, undefined);
});
