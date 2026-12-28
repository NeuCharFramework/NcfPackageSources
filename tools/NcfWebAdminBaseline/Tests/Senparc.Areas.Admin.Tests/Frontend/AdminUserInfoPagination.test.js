const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const adminRoot = path.resolve(__dirname, '../../../Senparc.Areas.Admin');

test('administrator list retains its pagination controls and bound total', function () {
    const page = fs.readFileSync(
        path.join(adminRoot, 'Areas/Admin/Pages/AdminUserInfo/Index.cshtml'),
        'utf8');
    const resources = fs.readdirSync(path.join(adminRoot, 'Resources'))
        .filter(file => /^AdminResource(?:\..+)?\.resx$/.test(file));

    assert.match(page, /<pagination :total="paginationQuery\.total"/);
    assert.match(page, /:page\.sync="listQuery\.pageIndex"/);
    assert.match(page, /:limit\.sync="listQuery\.pageSize"/);
    assert.match(page, /@@pagination="getList"/);
    assert.ok(resources.length > 0);

    for (const resource of resources) {
        const content = fs.readFileSync(path.join(adminRoot, 'Resources', resource), 'utf8');
        assert.match(content, /<data name="Admin\.Pagination\.Total"[^>]*><value>[^<]*\{total\}[^<]*<\/value><\/data>/);
    }
});
