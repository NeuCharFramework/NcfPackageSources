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
