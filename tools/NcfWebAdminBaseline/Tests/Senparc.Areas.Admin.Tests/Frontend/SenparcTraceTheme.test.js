const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');
const themePath = path.join(admin, 'wwwroot/css/Admin/Shared/AdminTheme.css');

test('dark theme covers SenparcTrace detail drawer content', function () {
    const theme = fs.readFileSync(themePath, 'utf8');

    for (const selector of [
        '.trace-page',
        '.trace-detail',
        '.trace-detail__heading',
        '.trace-detail pre',
        '.trace-detail .el-alert',
        '.trace-detail .el-button',
        '.trace-summary__value'
    ]) {
        assert.match(theme, new RegExp(selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')));
    }

    assert.match(theme, /\.trace-detail pre[\s\S]*background:\s*var\(--admin-code-bg\) !important/);
    assert.match(theme, /\.trace-detail pre[\s\S]*border-color:\s*var\(--admin-border\) !important/);
    assert.match(theme, /\.trace-detail \.el-alert[\s\S]*background:\s*#203a59 !important/);
});
