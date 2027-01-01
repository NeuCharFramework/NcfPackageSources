const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const componentsPath = path.resolve(
    __dirname,
    '../../../Senparc.Areas.Admin/wwwroot/js/Admin/Pages/Components/components.js');
const layoutCssPath = path.resolve(
    __dirname,
    '../../../Senparc.Areas.Admin/wwwroot/css/Admin/Shared/layout.css');

test('sidebar folders preserve preview expansion and keep a separate drill action', function () {
    const script = fs.readFileSync(componentsPath, 'utf8');

    assert.match(script, /<el-submenu v-else/);
    assert.doesNotMatch(script, /v-else-if="showDrillFolder"/);
    assert.match(script, /handleSubmenuMainClick/);
    assert.match(script, /event\.stopPropagation\(\);\s*this\.openChildren\(this\.item\)/);
    assert.match(script, /class="admin-nav-submenu-enter"/);
    assert.match(script, /admin-nav-submenu-row/);
});

test('layout css keeps submenu actions spaced and reveals the preview control on hover', function () {
    const css = fs.readFileSync(layoutCssPath, 'utf8');

    assert.match(css, /\.admin-nav-submenu-row\s*\{/);
    assert.match(css, /\.is-admin-nav-enterable > \.el-submenu__title/);
    assert.match(css, /\.admin-nav-submenu-main\s*\{[\s\S]*?gap:\s*8px/);
    assert.match(css, /\.el-submenu__title:hover > \.el-submenu__icon-arrow/);
    assert.match(css, /transition:\s*opacity \.2s ease, transform \.2s ease/);
    assert.match(css, /@media \(hover: none\)/);
    assert.match(css, /\.el-menu--inline > \.el-menu-item[\s\S]*padding-left: 14px !important/);
});

test('XNCF module roots receive a stable color marker from their module UID', function () {
    const script = fs.readFileSync(componentsPath, 'utf8');
    const css = fs.readFileSync(layoutCssPath, 'utf8');

    assert.match(script, /'admin-nav-xncf-module': item\.isXncfModule/);
    assert.match(script, /this\.item\.moduleUid/);
    assert.match(script, /--admin-nav-xncf-color/);
    assert.match(css, /\.admin-nav-xncf-module > \.el-submenu__title::before/);
});