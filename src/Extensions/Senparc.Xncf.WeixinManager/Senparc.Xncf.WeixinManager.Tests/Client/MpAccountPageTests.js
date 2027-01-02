'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { test } = require('node:test');

const pagesRoot = path.resolve(__dirname,
    '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager/MpAccount');
const indexPage = fs.readFileSync(path.join(pagesRoot, 'Index.cshtml'), 'utf8');
const editPage = fs.readFileSync(path.join(pagesRoot, 'Edit.cshtml'), 'utf8');

test('official account message URLs open outside the admin iframe', () => {
    assert.match(indexPage,
        /:href="'\/WeixinMp\/'\+ scope\.row\.name \+ '\?parameter=' \+ scope\.row\.id" target="_blank" rel="noopener noreferrer"/);
    assert.match(indexPage,
        /:href="'\/WeixinMp\/'\+ dialog\.data\.name \+ '\?parameter=' \+ dialog\.data\.id" target="_blank" rel="noopener noreferrer"/);
    assert.match(editPage,
        /href="\/WeixinMp\/@Model\.MpAccountDto\.Id" target="_blank" rel="noopener noreferrer"/);
});

test('official account diagnostics stay in per-account dialogs instead of page dumps', () => {
    assert.match(indexPage, /openDiagnostics\(scope\.row\)/);
    assert.match(indexPage, /diagnosticsDialog\.visible/);
    assert.match(indexPage, /Account\.Diagnostics/);
    assert.match(indexPage, /el-tab-pane/);
    assert.match(indexPage, /callbackDnsRows/);
    assert.match(indexPage, /callbackPingRows/);
    assert.match(indexPage, /Account\.CallbackCheckActionPing/);
    assert.match(indexPage, /CallbackIpsAjax/);
    assert.match(indexPage, /ApiDomainIpsAjax/);
    assert.match(indexPage, /CallbackCheckAjax/);
    assert.match(indexPage, /ClearQuotaAjax/);
    assert.doesNotMatch(indexPage, /JSON\.stringify\(callbackCheckResult/);
    assert.doesNotMatch(indexPage, /callbackIps\.join\('\\n'\)/);
    assert.doesNotMatch(indexPage, /width="520"/);
    assert.match(indexPage, /weixin-account-actions \{[^}]*flex-wrap:nowrap/);
    assert.match(indexPage, /width="320"/);
    assert.match(indexPage, /weixin-account-appid/);
});
