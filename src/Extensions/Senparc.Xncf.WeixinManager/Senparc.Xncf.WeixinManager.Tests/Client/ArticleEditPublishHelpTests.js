'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { test } = require('node:test');

const page = fs.readFileSync(path.resolve(__dirname,
    '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager/Article/Edit.cshtml'), 'utf8');

test('article editor explains that submit publish only sends a WeChat publish job', () => {
    assert.match(page, /el-icon-info/);
    assert.match(page, /Article\.PublishHint/);
    assert.match(page, /Article\.PublishHelp/);
    assert.match(page, /ncf-doc-help topic="weixin.articles"/);
    assert.match(page, /Article\.Publish/);
});
