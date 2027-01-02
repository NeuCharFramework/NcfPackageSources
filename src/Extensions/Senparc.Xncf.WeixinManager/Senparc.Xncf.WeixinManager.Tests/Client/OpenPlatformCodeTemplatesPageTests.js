'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { test } = require('node:test');
const vm = require('node:vm');

const pagePath = path.resolve(__dirname,
    '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager/OpenPlatform/CodeTemplates.cshtml');
const page = fs.readFileSync(pagePath, 'utf8');
const script = page.match(/<script>\s*([\s\S]*?)<\/script>/)[1]
    .replace(/accounts: @Html\.Raw\([^\n]+\),/, 'accounts: [],')
    .replace(/@Model\.[A-Za-z]+/g, '1')
    .replace(/@Url\.Page\("CodeTemplates"\)/g, '/Admin/WeixinManager/OpenPlatform/CodeTemplates');

function harness(responder = async () => ({ data: { success: true, data: {} } })) {
    let options;
    const requests = [];
    const messages = [];
    const prompts = [];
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
        window: { location: { origin: 'https://admin.example' } },
        console
    });
    vm.runInContext(script, context);
    const model = Object.assign(options.data, {
        $message: {
            error: text => messages.push({ type: 'error', text }),
            success: text => messages.push({ type: 'success', text })
        },
        $prompt: (message, title, options) => {
            prompts.push({ message, title, options });
            return Promise.resolve({ value: options.inputValue });
        }
    });
    for (const [name, method] of Object.entries(options.methods)) {
        model[name] = method.bind(model);
    }
    return { model, requests, messages, prompts };
}

test('code-template page uses list/add/delete handlers and protects deletion', () => {
    assert.match(page, /handler=ListAjax/);
    assert.match(page, /handler=AddAjax/);
    assert.match(page, /handler=DeleteAjax/);
    assert.match(page, /inputPattern: \/\^\\d\+\$\//);
    assert.match(page, /confirmation: String\(value\)\.trim\(\)/);
    assert.match(page, /exact template ID/);
    assert.doesNotMatch(page, /ComponentSecretProtected|componentAccessToken|component_access_token/);
});

test('code-template page loads drafts and templates from the selected account', async () => {
    const h = harness(async url => {
        assert.match(url, /handler=ListAjax/);
        assert.match(url, /accountId=7/);
        return {
            data: {
                success: true,
                data: {
                    drafts: [{ id: 12, userVersion: 'v1', isDraft: true }],
                    templates: [{ id: 21, userVersion: 'v2', isDraft: false }]
                }
            }
        };
    });
    h.model.accountId = 7;
    await h.model.loadTemplates();
    assert.equal(h.model.drafts[0].id, 12);
    assert.equal(h.model.templates[0].id, 21);
});

test('code-template page sends the selected draft to the add handler', async () => {
    const h = harness(async (url, data) => {
        if (url.includes('handler=AddAjax')) {
            assert.equal(data.accountId, 7);
            assert.equal(data.draftId, 12);
            return { data: { success: true, data: {} } };
        }
        assert.match(url, /handler=ListAjax/);
        return { data: { success: true, data: { drafts: [], templates: [] } } };
    });
    h.model.accountId = 7;
    await h.model.addDraft({ id: 12 });
    assert.equal(h.messages[0].type, 'success');
});

test('code-template page sends exact confirmation for delete', async () => {
    const h = harness(async (url, data) => {
        if (url.includes('handler=ListAjax')) {
            return { data: { success: true, data: { drafts: [], templates: [] } } };
        }
        assert.match(url, /handler=DeleteAjax/);
        assert.equal(data.templateId, 21);
        assert.equal(data.confirmation, '21');
        return { data: { success: true, data: {} } };
    });
    h.model.accountId = 7;
    await h.model.deleteTemplate({ id: 21 });
    assert.equal(h.prompts.length, 1);
    assert.equal(h.model.templates.length, 0);
});
