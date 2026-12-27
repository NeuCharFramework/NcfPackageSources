const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const root = path.resolve(__dirname, '../../Senparc.Xncf.WeixinManager');

test('account user navigation preserves the server-selected account and compatible query casing', function () {
    const page = fs.readFileSync(
        path.join(root, 'Areas/Admin/Pages/WeixinManager/WeixinUser/Index.cshtml'),
        'utf8');

    assert.match(page, /selectedMpAccountId:\s*@Model\.SelectedMpAccountId/);
    assert.match(page, /parsed\.mpid \|\| parsed\.mpId/);
    assert.match(page, /usedSingleAccountFallback/);
});
