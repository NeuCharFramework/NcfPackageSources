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

test('sidebar folders in drilldown mode render as flat enter rows instead of deep inline trees', function () {
    const script = fs.readFileSync(componentsPath, 'utf8');

    assert.match(script, /showDrillFolder/);
    assert.match(script, /v-else-if="showDrillFolder"/);
    assert.match(script, /class="admin-nav-drill-folder"/);
    assert.match(script, /!this\.navMenuSearching/);
    assert.match(script, /admin-nav-submenu-row/);
});

test('layout css keeps submenu actions on one line with capped inline indent', function () {
    const css = fs.readFileSync(layoutCssPath, 'utf8');

    assert.match(css, /\.admin-nav-submenu-row\s*\{/);
    assert.match(css, /\.is-admin-nav-enterable > \.el-submenu__title/);
    assert.match(css, /\.el-menu--inline > \.el-menu-item[\s\S]*padding-left: 14px !important/);
});