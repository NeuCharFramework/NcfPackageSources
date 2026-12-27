'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { test } = require('node:test');

const pageRoot = path.resolve(__dirname,
    '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager/Semantic');
const page = fs.readFileSync(path.join(pageRoot, 'Index.cshtml'), 'utf8');
const pageModel = fs.readFileSync(path.join(pageRoot, 'Index.cshtml.cs'), 'utf8');
const service = fs.readFileSync(
    path.join(pageRoot, '../../../../../Domain/Services/WeixinSemanticService.cs'),
    'utf8');

test('semantic page exposes a POST-only validated SemanticApi workflow', () => {
    assert.match(page, /handler=QueryAjax/);
    assert.match(page, /service\.post/);
    assert.doesNotMatch(page, /service\.get/);
    assert.match(pageModel, /OnPostQueryAjaxAsync/);
    assert.match(pageModel, /WeixinSemanticService/);
    assert.match(service, /SemanticApi\.SemanticSendAsync/);
    assert.match(service, /official-account\.semantic\.query/);
    assert.match(service, /ValidateRequest/);
});
