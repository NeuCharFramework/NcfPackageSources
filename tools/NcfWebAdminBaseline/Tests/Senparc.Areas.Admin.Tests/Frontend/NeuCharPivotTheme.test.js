const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');
const themePath = path.join(admin, 'wwwroot/css/Admin/Shared/AdminTheme.css');

test('dark theme covers NeuCharPivot settings and execution surfaces', function () {
    const theme = fs.readFileSync(themePath, 'utf8');

    for (const selector of [
        '.neuchar-page',
        '.pivot-page-editor',
        '.pivot-virtual-page',
        '.pivot-aggregate',
        '.pivot-access',
        '.user-pivot-page',
        '.neuchar-empty',
        '.pivot-editor-palette',
        '.pivot-editor-canvas',
        '.pivot-editor-node',
        '.user-pivot-editor',
        '.user-pivot-preview',
        '.access-detail-grid',
        '.aggregate-module-list .el-collapse-item__wrap',
        '.aggregate-result-html table',
        '.pivot-virtual-function'
    ]) {
        assert.match(theme, new RegExp(selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')));
    }

    assert.match(theme, /\.aggregate-module-list[\s\S]*background:\s*transparent !important/);
    assert.match(theme, /\.aggregate-panel-tabs[\s\S]*background:\s*transparent !important/);
    assert.match(
        theme,
        /\.pivot-editor-canvas[\s\S]*background:\s*var\(--admin-surface-muted\) !important/);
    assert.match(
        theme,
        /\.aggregate-result-html th[\s\S]*background:\s*var\(--admin-surface-muted\) !important/);
});
