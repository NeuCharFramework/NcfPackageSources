const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const test = require('node:test');

const layoutPath = path.resolve(
    __dirname,
    '../../../Senparc.Areas.Admin/Areas/Admin/Pages/Shared/_LocalizationScripts.cshtml');
const localizationEndpointPath = path.resolve(
    __dirname,
    '../../../Senparc.Areas.Admin/Areas/Admin/Pages/Localization.cshtml.cs');

function createLocalizationRuntime(vue) {
    const source = fs.readFileSync(layoutPath, 'utf8');
    const start = source.indexOf('<script>') + '<script>'.length;
    const end = source.indexOf('if (window.ELEMENT', start);
    assert.ok(start >= 0 && end > start);

    const script = source.slice(start, end);
    const window = { Vue: vue };
    const document = {
        readyState: 'complete',
        body: null
    };
    vm.runInNewContext(script, {
        window,
        document,
        MutationObserver: function () { },
        Node: { TEXT_NODE: 3, ELEMENT_NODE: 1 },
        NodeFilter: { SHOW_TEXT: 4, SHOW_ELEMENT: 1 }
    });
    return window;
}

test('Element UI message shortcuts remain available and translate their messages', function () {
    const calls = [];
    const message = function () { };
    message.error = value => calls.push(['error', value]);
    message.success = value => calls.push(['success', value]);
    const window = createLocalizationRuntime({ prototype: { $message: message } });
    window.ncfRegisterSourceTranslations({
        'Reviewer.ApprovalFailed': 'Approval failed'
    }, 'Admin');

    window.Vue.prototype.$message.error('Reviewer.ApprovalFailed');
    window.Vue.prototype.$message.success('Reviewer.ApprovalFailed');

    assert.deepEqual(calls, [
        ['error', 'Approval failed'],
        ['success', 'Approval failed']
    ]);
});

test('admin translations are loaded from a culture-specific cacheable endpoint', function () {
    const layout = fs.readFileSync(layoutPath, 'utf8');
    const endpoint = fs.readFileSync(localizationEndpointPath, 'utf8');

    assert.match(layout, /Url\.Page\("\/Localization", values:/);
    assert.match(layout, /window\.ncfI18n = window\.ncfI18n \|\| \{\}/);
    assert.doesNotMatch(layout, /JsonSerializer\.Serialize|@Html\.Raw/);
    assert.match(endpoint, /CacheControl = "public, max-age=3600/);
    assert.match(endpoint, /IfNoneMatch/);
    assert.match(endpoint, /window\.ncfRegisterSourceTranslations/);
});

test('source translation lookup falls back across namespaces instead of exposing keys', function () {
    const window = createLocalizationRuntime();
    window.ncfRegisterSourceTranslations({
        'User.FilterKeyword': 'OpenId / 昵称 / 备注'
    }, 'WeixinManager');
    window.ncfRegisterSourceTranslations({
        'Other.Key': 'Other value'
    }, 'OtherModule');

    assert.equal(window.ncfST('User.FilterKeyword'), 'OpenId / 昵称 / 备注');
    assert.equal(window.ncfST('Other.Key'), 'Other value');
    assert.equal(window.ncfI18n['User.FilterKeyword'], 'OpenId / 昵称 / 备注');
    assert.equal(window.ncfI18n['Other.Key'], 'Other value');
});
