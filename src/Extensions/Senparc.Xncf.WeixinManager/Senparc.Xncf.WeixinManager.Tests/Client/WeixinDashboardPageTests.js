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
