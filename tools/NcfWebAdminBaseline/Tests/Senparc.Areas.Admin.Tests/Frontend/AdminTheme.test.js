const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const theme = require('../../../Senparc.Areas.Admin/wwwroot/js/Admin/Shared/AdminTheme.js');
const themeCss = fs.readFileSync(
    path.join(__dirname, '../../../Senparc.Areas.Admin/wwwroot/css/Admin/Shared/AdminTheme.css'),
    'utf8'
);

test('theme preferences normalize to system, light, or dark', function () {
    assert.equal(theme.normalizePreference('dark'), 'dark');
    assert.equal(theme.normalizePreference('LIGHT'), 'light');
    assert.equal(theme.normalizePreference('unknown'), 'system');
});

test('system preference resolves from the operating system while explicit choices win', function () {
    assert.equal(theme.resolveTheme('system', true), 'dark');
    assert.equal(theme.resolveTheme('system', false), 'light');
    assert.equal(theme.resolveTheme('light', true), 'light');
    assert.equal(theme.resolveTheme('dark', false), 'dark');
});

test('dark dropdown dividers use dark border and surface colors', function () {
    assert.match(
        themeCss,
        /html\[data-admin-theme="dark"\] \.el-dropdown-menu__item--divided\s*\{\s*border-top-color:\s*var\(--admin-border-soft\);/
    );
    assert.match(
        themeCss,
        /html\[data-admin-theme="dark"\] \.el-dropdown-menu__item--divided::before\s*\{\s*background-color:\s*var\(--admin-surface\);/
    );
});
