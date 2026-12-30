const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');
const themePath = path.join(admin, 'wwwroot/css/Admin/Shared/AdminTheme.css');

test('dark theme covers Chat body-appended popovers and reference selector dialog', function () {
    const theme = fs.readFileSync(themePath, 'utf8');

    for (const selector of [
        '.chat-module-detail-popover',
        '.chat-context-overflow-popover',
        '.chat-launcher-popover',
        '.chat-module-selector-dialog',
        '.launcher-popover-content',
        '.module-selector-list-pane',
        '.module-selector-preview-pane',
        '.selector-module-row',
        '.module-selector-function-item',
        '.chat-module-selector-dialog .el-dialog__footer',
        '.chat-module-selector-dialog .el-tree-node__content'
    ]) {
        assert.match(theme, new RegExp(selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')));
    }

    assert.match(
        theme,
        /\.chat-module-detail-popover[\s\S]*\.module-selector-function-item[\s\S]*background:\s*var\(--chat-surface-muted\) !important/);
    assert.match(
        theme,
        /\.chat-module-selector-dialog \.el-dialog__footer[\s\S]*background:\s*var\(--chat-surface-deep\) !important/);
    assert.match(
        theme,
        /\.chat-module-selector-dialog[\s\S]*\.selector-module-row[\s\S]*background:\s*var\(--chat-surface-muted\) !important/);
});
