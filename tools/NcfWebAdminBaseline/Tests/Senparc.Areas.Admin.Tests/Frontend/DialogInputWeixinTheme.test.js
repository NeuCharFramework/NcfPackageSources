const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');
const themePath = path.join(admin, 'wwwroot/css/Admin/Shared/AdminTheme.css');

test('dark theme keeps every popup title readable', function () {
    const theme = fs.readFileSync(themePath, 'utf8');

    for (const selector of [
        '.el-dialog__title',
        '.el-drawer__title',
        '.el-popover__title',
        '.el-message-box__title',
        '.el-dialog__headerbtn',
        '.el-drawer__close-btn'
    ]) {
        assert.match(theme, new RegExp(selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')));
    }

    assert.match(theme, /\.el-dialog__title[\s\S]*color: var\(--admin-text\) !important/);
    assert.match(theme, /\.el-message-box__title[\s\S]*color: var\(--admin-text\) !important/);
});

test('dark theme covers all input variants and Weixin legacy controls', function () {
    const theme = fs.readFileSync(themePath, 'utf8');

    for (const selector of [
        '.el-input__inner',
        '.el-textarea__inner',
        '.el-input-number .el-input__inner',
        '.el-input-number__decrease',
        '.el-input-number__increase',
        '.form-control',
        '.weixin-manager-page .form-control',
        '#weixin-dashboard-app .wxmanager-item',
        '.weixin-manager-page .table th',
        '.weixin-manager-page .btn',
        '#weixin-claw-app',
        '.claw-table',
        '.claw-panel'
    ]) {
        assert.match(theme, new RegExp(selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')));
    }

    assert.match(theme, /\.el-input__inner[\s\S]*background-color: var\(--admin-input-bg\) !important/);
    assert.match(theme, /\.el-input-number__decrease,[\s\S]*\.el-input-number__increase[\s\S]*background-color: var\(--admin-input-bg\) !important/);
    assert.match(theme, /\.el-input-number__increase\.is-disabled[\s\S]*background-color: var\(--admin-surface-muted\) !important/);
    assert.match(theme, /\.form-control[\s\S]*background-color: var\(--admin-input-bg\) !important/);
    assert.match(theme, /\.admin-content \.weixin-manager-page \.form-control[\s\S]*color: var\(--admin-text\) !important/);
    assert.match(theme, /#weixin-dashboard-app \.wxmanager-item[\s\S]*background-color: var\(--admin-surface\) !important/);
    assert.match(theme, /\.weixin-manager-page \.table th[\s\S]*background-color: var\(--admin-surface-muted\) !important/);
    assert.match(theme, /#weixin-claw-app[\s\S]*\.claw-table/);
    assert.match(theme, /\.claw-table[\s\S]*background-color: var\(--admin-surface\) !important/);
});
