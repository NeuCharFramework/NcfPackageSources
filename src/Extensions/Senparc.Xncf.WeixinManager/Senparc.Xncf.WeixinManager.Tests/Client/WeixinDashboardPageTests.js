'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { test } = require('node:test');

const pagesRoot = path.resolve(__dirname,
    '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager');
const page = fs.readFileSync(path.join(pagesRoot, 'Index.cshtml'), 'utf8');
const pageModel = fs.readFileSync(path.join(pagesRoot, 'Index.cshtml.cs'), 'utf8');

test('dashboard uses the unified WeixinManager card theme and current workbench routes', () => {
    assert.match(page, /_WeixinManagerPageStyles/);
    assert.match(page, /NcfAdminEmbeddedFeatures.*new\[\]\s*\{\s*"tabs"\s*\}/);
    assert.match(page, /Admin\/WeixinManager\/Platform\?uid=/);
    assert.match(page, /Admin\/WeixinManager\/TokenHealth\?uid=/);
    assert.match(page, /Admin\/WeixinManager\/Capabilities\?uid=/);
    assert.match(page, /Admin\/WeixinManager\/Audit\?uid=/);
    assert.doesNotMatch(page, /href="#"|href="#"/);
});

test('dashboard uses the connected-account count and stable token status codes', () => {
    assert.match(page, /count\.registeredMpAccountCount/);
    assert.match(pageModel, /bag\.AccessTokenExpireTime > SystemTime\.Now/);
    assert.match(pageModel, /if \(ids == null \|\| ids\.Length == 0\)/);
    assert.match(pageModel, /status = "valid"/);
    assert.match(pageModel, /status = "expired"/);
    assert.match(pageModel, /status = "not_registered"/);
    assert.match(pageModel, /status = "missing_app_id"/);
});

test('WeixinManager Element UI account options preserve numeric IDs', () => {
    const files = [];
    const visit = directory => {
        for (const entry of fs.readdirSync(directory, { withFileTypes: true })) {
            const fullPath = path.join(directory, entry.name);
            if (entry.isDirectory()) {
                visit(fullPath);
            } else if (entry.name.endsWith('.cshtml')) {
                files.push(fullPath);
            }
        }
    };
    visit(pagesRoot);

    for (const file of files) {
        const lines = fs.readFileSync(file, 'utf8').split(/\r?\n/);
        for (const line of lines.filter(item => item.includes('<el-option') && item.includes('@account.Id'))) {
            assert.match(line, /:value="@account\.Id"/, file);
        }
        for (const line of lines.filter(item => item.includes('<el-option') && item.includes('@authorizer.Id'))) {
            assert.match(line, /:value="@authorizer\.Id"/, file);
        }
    }
});

test('dashboard exposes the account-options refresh handler', () => {
    assert.match(pageModel, /OnGetAccountOptionsAjaxAsync/);
    assert.match(pageModel, /officialAccounts/);
    assert.match(pageModel, /miniProgramAccounts/);
    assert.match(pageModel, /paymentAccounts/);
    assert.match(pageModel, /workWeixinAccounts/);
    assert.match(pageModel, /openPlatformAccounts/);
});
