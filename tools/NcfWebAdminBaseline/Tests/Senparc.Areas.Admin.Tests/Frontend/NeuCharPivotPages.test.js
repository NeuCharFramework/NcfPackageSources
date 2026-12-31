const assert = require('node:assert/strict');
const test = require('node:test');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const Vue = require('../../../Senparc.Web/wwwroot/lib/vue/vue.js');

const scripts = path.resolve(__dirname, '../../../Senparc.Areas.Admin/wwwroot/js/Admin/Pages/NeuCharPivot');
const definition = { pageKey: 'module:overview', title: 'Initial', nodes: [] };
const ok = data => ({ success: true, data });

function page(script, responses) {
    const requests = [];
    const messages = [];
    const root = {
        dataset: {
            pageKey: 'MODULE:overview', definitionUrl: 'definition', saveUrl: 'save',
            submitUrl: '?handler=Submit', publishUrl: '?handler=Publish', executeUrl: 'execute',
            saveFailed: 'save failed', invalid: 'invalid', saved: 'saved'
        },
        querySelector: () => ({ value: 'verification' })
    };
    let instance;
    function Mount({ data, methods, computed }) {
        instance = new Vue({ data, methods, computed });
        instance.$message = { error: text => messages.push(text), success: text => messages.push(text) };
    }
    Mount.component = () => {};
    const context = {
        window: {}, Vue: Mount, document: { getElementById: () => root },
        async fetch(url, options) {
            requests.push({ url, options });
            const response = responses.shift();
            return response instanceof Response ? response : Response.json(response);
        }
    };
    for (const file of ['common.js', script]) {
        vm.runInNewContext(fs.readFileSync(path.join(scripts, file), 'utf8'), context);
    }
    return { instance, messages, requests, ui: context.window.NeuCharPivotUi };
}

test('catalog, draft, independent review and publication use the returned revision', async () => {
    const draft = { revision: 2, changeSetId: 'second', status: 'Draft' };
    const { instance, requests, ui } = page('Editor.js', [
        ok({ definitionJson: JSON.stringify(definition), revision: 1, status: 'Draft' }),
        ok(ok(draft)),
        ok({ success: true, status: 'AwaitingApproval' }),
        ok({ ...draft, definitionJson: JSON.stringify({ ...definition, title: 'New' }), status: 'Approved' }),
        ok({ success: true, status: 'Promoted' })
    ]);
    assert.equal(ui.pagePayload(ok(ok({ editorUrl: '/Admin/Editor' }))).editorUrl, '/Admin/Editor');
    await instance.load();
    instance.definition.title = 'New';
    assert.equal(instance.canSubmit, false);
    await Promise.all([instance.save(), instance.save()]);
    assert.equal(requests.length, 2);
    assert.equal(JSON.parse(requests[1].options.body).expectedRevision, 1);
    assert.equal(requests[1].options.headers.RequestVerificationToken, 'verification');
    assert.equal(instance.revision, 2);
    assert.equal(instance.canSubmit, true);
    await instance.submit();
    assert.equal(requests[2].url, '?handler=Submit&revision=2');
    await instance.publish();
    assert.equal(requests.length, 3);
    await instance.load();
    await instance.publish();
    assert.equal(requests[4].url, '?handler=Publish&revision=2');
    assert.equal(instance.status, 'Promoted');
});

test('invalid access IDs, conflicts and malformed saves never silently advance a revision', async () => {
    const { instance, messages } = page('Editor.js', [
        ok({ definitionJson: JSON.stringify(definition), revision: 3, status: 'Draft' }),
        ok({ success: false, errorMessage: 'denied' }),
        ok(ok({ revision: 0 })),
        Response.json({ errorMessage: 'stale' }, { status: 409 })
    ]);
    await instance.load();
    instance.accessUserIdsText = 'invalid';
    assert.equal(instance.canSave, false);
    instance.accessUserIdsText = '2，8';
    await instance.save();
    await instance.save();
    await instance.save();
    assert.deepEqual(messages, ['denied', 'save failed', 'stale']);
    assert.equal(instance.revision, 3);
    assert.equal(instance.dirty, true);
    assert.equal(instance.canSubmit, false);
});

test('published pages load data, wait for button actions and clear stale results on access errors', async () => {
    const nodes = [
        { type: 'Function', id: 'query' },
        { type: 'Function', id: 'action' },
        { type: 'Button', properties: { functionNodeId: 'action' } }
    ];
    const { instance, requests, messages } = page('Virtual.js', [
        ok({ published: true, definitionJson: JSON.stringify({ ...definition, nodes }) }),
        ok({ success: true, json: '[{"name":"example"}]' }),
        ok({ success: false, errorMessage: 'action denied' }),
        new Response(null, { status: 403 })
    ]);
    await instance.load();
    assert.equal(instance.published, true);
    assert.equal(instance.dataMap.query[0].name, 'example');
    assert.equal(requests.length, 2);
    await Promise.all([instance.invoke(nodes[2]), instance.invoke(nodes[2])]);
    assert.equal(requests.length, 3);
    assert.deepEqual(messages, ['action denied']);
    await instance.load();
    assert.match(instance.loadError, /403/);
    assert.equal(instance.published, false);
    assert.equal(instance.dataMap.query, undefined);
});
