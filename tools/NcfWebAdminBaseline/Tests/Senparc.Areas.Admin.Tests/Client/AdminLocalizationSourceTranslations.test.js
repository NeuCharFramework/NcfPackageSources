const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const test = require('node:test');

const layoutPath = path.resolve(
    __dirname,
    '../../../Senparc.Areas.Admin/Areas/Admin/Pages/Shared/_LocalizationScripts.cshtml');

function createLocalizationRuntime() {
    const source = fs.readFileSync(layoutPath, 'utf8');
    const start = source.indexOf('window.ncfRegisterSourceTranslations =');
    const end = source.indexOf('window.ncfRegisterSourceTranslations(@Html.Raw', start);
    assert.ok(start >= 0 && end > start);

    const script = source.slice(start, end);
    const window = {};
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
