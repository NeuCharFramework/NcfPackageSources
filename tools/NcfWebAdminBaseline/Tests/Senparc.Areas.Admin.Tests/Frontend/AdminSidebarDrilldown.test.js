const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const test = require('node:test');
const navMenu = require('../../../Senparc.Areas.Admin/wwwroot/js/Admin/Shared/AdminNavMenu.js');

const componentsPath = path.resolve(
    __dirname,
    '../../../Senparc.Areas.Admin/wwwroot/js/Admin/Pages/Components/components.js');
const layoutCssPath = path.resolve(
    __dirname,
    '../../../Senparc.Areas.Admin/wwwroot/css/Admin/Shared/layout.css');
const menuPageModelPath = path.resolve(
    __dirname,
    '../../../Senparc.Areas.Admin/Areas/Admin/Pages/Index.cshtml.cs');
const modernSkinPath = path.resolve(
    __dirname,
    '../../../Senparc.Areas.Admin/wwwroot/css/Admin/Shared/AdminModernSkin.css');
const moduleColorPath = path.resolve(
    __dirname,
    '../../../Senparc.Areas.Admin/wwwroot/js/Admin/Shared/AdminModuleColor.js');
const navMenuScriptPath = path.resolve(
    __dirname,
    '../../../Senparc.Areas.Admin/wwwroot/js/Admin/navMenu.js');

test('sidebar menu indexes fall back to IDs when legacy menu entries omit indexes', function () {
    let sidebarItem;
    vm.runInNewContext(fs.readFileSync(componentsPath, 'utf8'), {
        Vue: {
            component(name, options) {
                if (name === 'sidebar-item') {
                    sidebarItem = options;
                }
            }
        },
        Store: {},
        window: {},
        console
    });

    assert.equal(sidebarItem.computed.menuIndex.call({ item: { id: 'legacy-menu' } }), 'legacy-menu');
    assert.equal(sidebarItem.computed.menuIndex.call({ item: { id: 'menu-id', index: 'menu-index' } }), 'menu-index');
    assert.match(sidebarItem.template, /<el-menu-item :index="menuIndex"\s+:data-menu-index="menuIndex"/);
    assert.match(sidebarItem.template, /<el-submenu v-else\s+:index="menuIndex"\s+:data-menu-index="menuIndex"/);
});

test('tab activation opens only registered ancestor menu entries after Vue updates', function () {
    const pendingTicks = [];
    const opened = [];
    const menu = {
        items: {},
        open(index) {
            opened.push(index);
            return this.items[index].indexPath;
        }
    };
    const store = {
        state: {
            navMenu: {
                navMenuList: [{
                    id: 'folder',
                    children: [{
                        id: 'nested',
                        children: [{ id: 'page', url: '/Admin/Page', children: [] }]
                    }]
                }],
                openedMenus: [],
                navigationPath: []
            },
            adminTabs: {
                tabs: [{ id: 'page-tab', menuIndex: 'page', url: '/Admin/Page' }],
                activeId: 'page-tab'
            }
        },
        commit(name, value) {
            if (name === 'setNavigationPath') {
                this.state.navMenu.navigationPath = value;
            } else if (name === 'changeOpenedMenus') {
                this.state.navMenu.openedMenus = value;
            }
        }
    };
    const window = {
        NCF_ADMIN_TABS_TEXT: {},
        NcfAdminNavMenu: navMenu,
        top: {},
        location: { search: '' },
        sessionStorage: { getItem() { return null; }, setItem() {} },
        addEventListener() {},
        requestAnimationFrame() {}
    };
    const document = {
        readyState: 'loading',
        body: { classList: { contains() { return false; } } },
        addEventListener() {},
        querySelectorAll(selector) {
            return selector === '.el-aside-index .el-menu' ? [{ __vue__: menu }] : [];
        },
        querySelector() { return null; }
    };
    const context = {
        window,
        document,
        Vue: {
            prototype: {},
            nextTick(callback) { pendingTicks.push(callback); }
        },
        Store: store,
        NCF_ADMIN_NAV_STORAGE_KEYS: { openedMenus: 'openedMenus', scrollTop: 'scrollTop' },
        service: { get() { return new Promise(() => {}); } },
        console
    };

    vm.runInNewContext(fs.readFileSync(navMenuScriptPath, 'utf8'), context);
    assert.doesNotThrow(() => window.ncfSyncAdminMenuSelection('page', '/Admin/Page'));
    menu.items = { folder: { indexPath: ['folder'] } };
    pendingTicks.forEach(callback => callback());

    assert.deepEqual(opened, ['folder']);
});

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
    const menuPageModel = fs.readFileSync(menuPageModelPath, 'utf8');
    const tabsScript = fs.readFileSync(
        path.resolve(__dirname, '../../../Senparc.Areas.Admin/wwwroot/js/Admin/Shared/AdminTabs.js'),
        'utf8');
    const colorScript = fs.readFileSync(moduleColorPath, 'utf8');

    assert.match(script, /'admin-nav-xncf-module': item\.isXncfModule/);
    assert.match(script, /window\.NcfAdminModuleColor\.fromUid\(this\.item\.moduleUid\)/);
    assert.match(script, /--admin-nav-xncf-color/);
    assert.match(tabsScript, /moduleColor\.fromUid\(uid\)/);
    assert.match(colorScript, /var colors = \['#60a5fa', '#a78bfa', '#34d399', '#fbbf24', '#fb7185', '#22d3ee', '#fb923c', '#4ade80'\]/);
    assert.match(css, /\.admin-nav-xncf-module > \.el-submenu__title::before/);
    assert.match(menuPageModel, /if \(xncfRegister != null\)\s*\{\s*xncfModuleMetadata\[item\.Id\] = \(item\.MenuName, xncfRegister\.Uid\);/);
});

test('XNCF modules without child pages retain direct navigation and display the module color marker', function () {
    const script = fs.readFileSync(componentsPath, 'utf8');
    const css = fs.readFileSync(layoutCssPath, 'utf8');

    assert.match(script, /<el-menu-item[\s\S]*?'admin-nav-xncf-module': item\.isXncfModule[\s\S]*?@click="link\(item\)"/);
    assert.match(css, /\.el-menu-item\.admin-nav-xncf-module::before/);
});

test('active module menu blends its module accent into purple, with purple fallback', function () {
    const skin = fs.readFileSync(modernSkinPath, 'utf8');

    assert.match(skin, /\.el-menu-item\.is-active\s*\{[\s\S]*linear-gradient\(135deg, var\(--admin-nav-xncf-color, #667eea\), rgba\(118, 75, 162, \.92\)\)/);
});

test('sidebar pins ancestors from the exposed row below the stack and clips to the scrollbar shell', function () {
    const script = fs.readFileSync(navMenuScriptPath, 'utf8');
    const css = fs.readFileSync(layoutCssPath, 'utf8');
    const darkTheme = fs.readFileSync(
        path.resolve(__dirname, '../../../Senparc.Areas.Admin/wwwroot/css/Admin/Shared/AdminTheme.css'),
        'utf8');

    assert.match(script, /function stickyAncestorTitles\(scrollWrap, stickyHeight\)/);
    assert.match(script, /var visibleTop = viewport\.top \+ stickyHeight/);
    assert.match(script, /document\.elementFromPoint\(scanX\[xIndex\], y\)/);
    assert.match(script, /hit\.closest\('\.el-submenu__title, \.el-menu-item'\)/);
    assert.match(script, /titleRect\.top \+ titleRect\.height \* 0\.8 <= viewport\.top &&\s*submenuRect\.bottom > visibleTop/);
    assert.match(script, /while \(submenu && scrollWrap\.contains\(submenu\)\)/);
    assert.match(script, /ancestors\.push\(title\)/);
    assert.match(script, /ancestors\.reverse\(\)/);
    assert.match(script, /function updateStickyNavAncestors\(scrollWrap\)/);
    assert.match(script, /var overlayHost = scrollbar && scrollbar\.classList\.contains\('el-scrollbar'\)/);
    assert.match(script, /overlayHost\.appendChild\(overlay\)/);
    assert.match(script, /hostRect\.right - viewport\.left/);
    assert.match(script, /for \(var pass = 0; pass <= scrollWrap\.querySelectorAll\('\.el-submenu'\)\.length; pass \+= 1\)/);
    assert.match(script, /new MutationObserver/);
    assert.match(css, /\.el-aside-index \.el-scrollbar\s*\{[\s\S]*overflow:\s*hidden/);
    assert.match(css, /\.admin-nav-sticky-ancestors\s*\{[\s\S]*position:\s*absolute/);
    assert.match(css, /max-width:\s*100%/);
    assert.match(css, /\.admin-nav-sticky-ancestor\s*>\s*\.el-submenu__title/);
    assert.match(darkTheme, /html\[data-admin-theme="dark"\] \.admin-nav-sticky-ancestors/);
});