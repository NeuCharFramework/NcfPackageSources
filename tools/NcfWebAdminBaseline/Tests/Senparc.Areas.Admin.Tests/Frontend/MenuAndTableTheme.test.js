const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');
const themePath = path.join(admin, 'wwwroot/css/Admin/Shared/AdminTheme.css');
const menuPath = path.join(admin, 'wwwroot/css/Admin/Menu/Menu.css');

test('dark theme overrides Menu configuration mode light surfaces', function () {
    const theme = fs.readFileSync(themePath, 'utf8');

    for (const selector of [
        '.menu-config-mode',
        '.menu-config-item',
        '.menu-config-item.is-drag-over',
        '.menu-config-sort-input',
        '.menu-config-actions .el-button',
        '.sticky-clone'
    ]) {
        assert.match(theme, new RegExp(selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')));
    }

    assert.match(theme, /\.menu-config-item[\s\S]*background-color: var\(--admin-surface\) !important/);
    assert.match(theme, /\.menu-config-sort-input[\s\S]*background-color: var\(--admin-input-bg\) !important/);
    assert.match(theme, /\.sticky-clone[\s\S]*background-color: var\(--admin-surface\) !important/);
});

test('dark theme covers every Element table layer and interaction state', function () {
    const theme = fs.readFileSync(themePath, 'utf8');

    for (const selector of [
        '.el-table__inner-wrapper',
        '.el-table__header-wrapper',
        '.el-table__body-wrapper',
        '.el-table__fixed',
        '.el-table__fixed-right',
        '.el-table__fixed-header-wrapper',
        '.el-table__empty-block',
        '.el-table__append-wrapper',
        '.el-table__row--striped',
        '.el-table .el-checkbox__inner',
        '.table-striped tbody tr:nth-of-type(odd)',
        'body .el-table',
        'body .el-table .el-table__header th.el-table__cell'
    ]) {
        assert.match(theme, new RegExp(selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')));
    }

    assert.match(theme, /\.el-table \.el-table__body td\.el-table__cell[\s\S]*background-color: var\(--admin-surface\) !important/);
    assert.match(theme, /\.el-table \.el-table__header th\.el-table__cell[\s\S]*background-color: var\(--admin-surface-muted\) !important/);
    assert.match(theme, /\.el-table \.el-table__body tr:hover > td\.el-table__cell[\s\S]*background-color: #2a3950 !important/);
    assert.match(theme, /\.table-hover tbody tr:hover td[\s\S]*background-color: #2a3950 !important/);
    assert.match(theme, /body \.el-table[\s\S]*background-color: var\(--admin-surface\) !important/);

    const menu = fs.readFileSync(menuPath, 'utf8');
    assert.match(menu, /\.el-table[\s\S]*background-color: #fff !important/);
    assert.match(menu, /\.menu-config-item[\s\S]*background: #fff/);
});
