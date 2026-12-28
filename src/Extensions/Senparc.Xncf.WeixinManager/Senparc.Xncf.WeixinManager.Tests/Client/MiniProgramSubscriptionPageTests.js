'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { test } = require('node:test');

const pageRoot = path.resolve(__dirname,
    '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager/MiniProgram');
const page = fs.readFileSync(path.join(pageRoot, 'Subscriptions.cshtml'), 'utf8');
const pageModel = fs.readFileSync(path.join(pageRoot, 'Subscriptions.cshtml.cs'), 'utf8');
const service = fs.readFileSync(path.join(pageRoot, '../../../../../Domain/Services/WeixinMiniProgramService.cs'), 'utf8');

test('Mini Program subscription page calls the real template and send handlers', () => {
    assert.match(page, /request\('TemplatesAjax'/);
    assert.match(page, /request\('SendAjax'/);
    assert.match(page, /if \(!body\.success\) throw new Error/);
    assert.match(pageModel, /GetSubscriptionTemplatesAsync/);
    assert.match(pageModel, /SendSubscriptionMessageAsync/);
    assert.match(service, /NewTmplApi\.GetPubTemplateTitlesAsync/);
    assert.match(service, /NewTmplApi\.GetTemplateListAsync/);
    assert.match(service, /NewTmplApi\.GetPubTemplateKeyWordsByIdAsync/);
    assert.match(service, /NewTmplApi\.AddTemplateAsync/);
    assert.match(service, /MessageApi\.SendSubscribeAsync/);
});
