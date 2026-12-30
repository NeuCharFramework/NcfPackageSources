const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');

test('dark theme replaces Element loading white mask and spinner colors', function () {
    const theme = fs.readFileSync(
        path.join(admin, 'wwwroot/css/Admin/Shared/AdminTheme.css'),
        'utf8');

    assert.match(theme, /html\[data-admin-theme="dark"\] \.el-loading-mask[\s\S]*rgba\(17, 24, 39, \.78\)/);
    assert.match(theme, /\.el-loading-spinner \.el-loading-text[\s\S]*var\(--admin-link\)/);
    assert.match(theme, /\.el-loading-spinner \.path[\s\S]*stroke: var\(--admin-link\)/);
    assert.match(theme, /\.admin-chat-container \.el-loading-mask[\s\S]*rgba\(17, 24, 39, \.84\)/);
});
