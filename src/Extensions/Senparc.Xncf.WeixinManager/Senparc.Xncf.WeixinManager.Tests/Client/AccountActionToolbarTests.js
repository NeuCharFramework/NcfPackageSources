const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const pages = path.resolve(
    __dirname,
    '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager');

test('account-driven workbenches expose settings, create and refresh actions', function () {
    const toolbar = fs.readFileSync(path.join(pages, '_WeixinAccountActions.cshtml'), 'utf8');
    assert.match(toolbar, /AccountActions\.Settings/);
    assert.match(toolbar, /AccountActions\.New/);
    assert.match(toolbar, /AccountActions\.Refresh/);
    assert.match(toolbar, /AccountActions\.Empty/);
    assert.match(toolbar, /ncfRefreshWeixinAccounts/);
    assert.doesNotMatch(toolbar, /location\.reload/);
    assert.match(toolbar, /AccountOptionsAjax/);

    for (const relativePath of [
        'Analytics.cshtml',
        'Operations/Index.cshtml',
        'MiniProgram/Subscriptions.cshtml',
        'Payment/ApiV3.cshtml',
        'WorkWeixin/Inventory.cshtml',
        'OpenPlatform/Authorization.cshtml'
    ]) {
        const source = fs.readFileSync(path.join(pages, relativePath), 'utf8');
        assert.match(
            source,
            /PartialAsync\("~\/Areas\/Admin\/Pages\/WeixinManager\/_WeixinAccountActions\.cshtml"\)/,
            relativePath);
        assert.doesNotMatch(source, /PartialAsync\("\.\.\/_WeixinAccountActions"\)/, relativePath);
    }
});

test('account selectors use refreshed Vue collections for non-official platforms', function () {
    for (const relativePath of [
        'MiniProgram/Analytics.cshtml',
        'MiniProgram/Links.cshtml',
        'MiniProgram/Releases.cshtml',
        'MiniProgram/Subscriptions.cshtml',
        'MiniProgram/Testers.cshtml',
        'OpenPlatform/Authorization.cshtml',
        'OpenPlatform/CodeTemplates.cshtml',
        'OpenPlatform/Diagnostics.cshtml',
        'WorkWeixin/Messaging.cshtml'
    ]) {
        const source = fs.readFileSync(path.join(pages, relativePath), 'utf8');
        assert.match(source, /v-for="account in accounts"/, relativePath);
        assert.match(source, /accounts:\s*@Html\.Raw/, relativePath);
    }
});
