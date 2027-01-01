'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const { test } = require('node:test');

const pagePath = path.resolve(__dirname,
    '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager/OpenPlatform/Cloud.cshtml');
const page = fs.readFileSync(pagePath, 'utf8');

function harness(responder) {
    const script = [...page.matchAll(/<script>\s*([\s\S]*?)<\/script>/g)]
        .find(item => item[1].includes('new Vue'))[1]
        .replace(/const operations = @Html.Raw\([\s\S]*?\);/,
            "const operations = [{Name:'Environments', NeedsEnv:false, NeedsName:false}];")
        .replace(/authorizers: @Html.Raw\([\s\S]*?\),\s*accountsConfigured:/,
            'authorizers: [], accountsConfigured:')
        .replace(/@\(Model\.Accounts\.Count > 0 \? "true" : "false"\)/g, 'true')
        .replace(/@Model\.\w+/g, '7')
        .replace(/@Url.Page\("Cloud"\)/g, '/cloud');
    let options;
    const requests = [];
    const errors = [];
    vm.runInNewContext(script, {
        Vue: function (config) { options = config; },
        service: {
            async get(url, requestOptions) {
                requests.push({ url, requestOptions });
                return responder(url);
            },
            post() { throw new Error('unexpected POST'); }
        },
        ncfST: key => key
    });
    const model = Object.assign(options.data, options.methods, {
        $message: { error: text => errors.push(text) }
    });
    for (const [name, getter] of Object.entries(options.computed))
        Object.defineProperty(model, name, { get: getter });
    return { model, requests, errors };
}

test('changing Open Platform account reloads its authorizers and clears previous query state', async () => {
    const { model, requests, errors } = harness(async url => ({
        data: {
            success: true,
            data: { items: [{ id: 21, authorizerAppId: 'wx-auth-2', nickName: 'Second app' }] }
        }
    }));
    model.accountId = 9;
    model.authorizerId = 11;
    model.result = { old: true };
    model.lastError = 'old error';

    await model.changeAccount();

    assert.match(requests[0].url, /handler=AuthorizersAjax/);
    assert.match(requests[0].url, /accountId=9/);
    assert.deepEqual(model.authorizers[0], { id: 21, authorizerAppId: 'wx-auth-2', nickName: 'Second app' });
    assert.equal(model.authorizerId, 21);
    assert.equal(model.result, null);
    assert.equal(model.lastError, '');
    assert.deepEqual(errors, []);
});
