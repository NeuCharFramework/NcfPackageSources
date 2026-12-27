const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');
const themePath = path.join(admin, 'wwwroot/css/Admin/Shared/AdminTheme.css');

test('dark theme keeps NeuCharPivot editor text readable', function () {
    const theme = fs.readFileSync(themePath, 'utf8');

    for (const selector of [
        '.pivot-editor-palette-item span',
        '.pivot-editor-palette-item small',
        '.pivot-editor-node-preview',
        '.pivot-editor-meta .el-form-item__label',
        '.pivot-editor-inspector .el-form-item__label',
        '.pivot-editor-help',
        '.pivot-editor-no-selection',
        '.pivot-editor-palette-item:hover'
    ]) {
        assert.match(theme, new RegExp(selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')));
    }

    assert.match(theme, /\.pivot-editor-palette-item span[\s\S]*color: var\(--admin-text\) !important/);
    assert.match(theme, /\.pivot-editor-palette-item small[\s\S]*color: var\(--admin-text-secondary\) !important/);
    assert.match(theme, /\.pivot-editor-palette-item:hover[\s\S]*background: #2a3950 !important/);
    assert.match(theme, /\.pivot-editor-palette-item:hover :where\([\s\S]*color: #fff !important/);
});
