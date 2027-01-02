const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const adminRoot = path.resolve(__dirname, '../../../Senparc.Areas.Admin');

test('home dashboard data and ECharts load only when the home tab is active', function () {
    const page = fs.readFileSync(
        path.join(adminRoot, 'Areas/Admin/Pages/Index.cshtml'),
        'utf8');
    const script = fs.readFileSync(
        path.join(adminRoot, 'wwwroot/js/Admin/Pages/Index/Index.js'),
        'utf8');

    assert.doesNotMatch(page, /<script src="~\/lib\/echarts\/dist\/echarts\.js"><\/script>/);
    assert.match(page, /NCF_ADMIN_ECHARTS_URL/);
    assert.match(script, /homeDashboardLoaded: false/);
    assert.match(script, /this\.loadHomeDashboard\(\);/);
    assert.match(script, /if \(!this\.homeDashboardActive \|\| this\.homeDashboardLoaded\)/);
    assert.match(script, /this\.ensureEcharts\(\)/);
});

test('embedded admin pages skip shell-only scripts unless they opt into a feature', function () {
    const layout = fs.readFileSync(
        path.join(adminRoot, 'Areas/Admin/Pages/Shared/_Layout_Vue.cshtml'),
        'utf8');

    assert.match(layout, /loadEmbeddedAdminTabs/);
    assert.match(layout, /loadEmbeddedPromptFeatures/);
    assert.match(layout, /if \(!isEmbedded\)[\s\S]*?VoiceNavigation\.js/);
    assert.match(layout, /if \(loadEmbeddedPromptFeatures\)[\s\S]*?PromptReferences\.js/);
    assert.doesNotMatch(layout, /<script src="~\/js\/Admin\/dompurify\.min\.js"><\/script>/);
});

test('embedded admin pages without tabs render content without Store-bound shell markup', function () {
    const layout = fs.readFileSync(
        path.join(adminRoot, 'Areas/Admin/Pages/Shared/_Layout_Vue.cshtml'),
        'utf8');
    const shellStart = layout.indexOf('@if (loadEmbeddedAdminTabs)');
    const fallbackStart = layout.indexOf('    else\n', shellStart);
    const fallbackEnd = layout.indexOf('    <div id="ncf-global-function-host"></div>', fallbackStart);

    assert.ok(shellStart >= 0);
    assert.ok(fallbackStart > shellStart);
    assert.ok(fallbackEnd > fallbackStart);

    const fallback = layout.slice(fallbackStart, fallbackEnd);
    assert.match(fallback, /<div id="app" class="ncf-admin-embedded-content">[\s\S]*<div class="admin-content">[\s\S]*<div class="ifram-wrapper ncf-admin-page-pending"[^>]*>[\s\S]*@RenderBody\(\)/);
    assert.match(fallback, /ifram-wrapper ncf-admin-page-pending[^>]*v-cloak/);
    assert.match(fallback, /@RenderSection\("breadcrumbs", false\)/);
    assert.doesNotMatch(fallback, /\bStore\./);
});

test('embedded page content is revealed only after its Vue root mounts', function () {
    const layout = fs.readFileSync(
        path.join(adminRoot, 'Areas/Admin/Pages/Shared/_Layout_Vue.cshtml'),
        'utf8');

    assert.match(layout, /ncf-admin-page-pending/);
    assert.match(layout, /hasMountedVue/);
    assert.match(layout, /layoutRoot && layoutRoot\.__vue__/);
    assert.match(layout, /content\.removeAttribute\('v-cloak'\)/);
    assert.match(layout, /Vue 页面未在预期时间内完成挂载/);
    assert.doesNotMatch(layout, /embeddedAdminContent\.removeAttribute\('v-cloak'\)/);
});

test('account and help controls stay in the sidebar footer outside menu scrolling', function () {
    const layout = fs.readFileSync(
        path.join(adminRoot, 'Areas/Admin/Pages/Shared/_Layout_Vue.cshtml'),
        'utf8');
    const sidebarStart = layout.indexOf('<el-aside');
    const sidebarEnd = layout.indexOf('</el-aside>', sidebarStart);
    const sidebar = layout.slice(sidebarStart, sidebarEnd);
    const scrollbarEnd = sidebar.indexOf('</el-scrollbar>');
    const footerStart = sidebar.indexOf('class="admin-nav-footer"');
    const headerStart = layout.indexOf('<el-header class="admin-header">');
    const headerEnd = layout.indexOf('</el-header>', headerStart);
    const header = layout.slice(headerStart, headerEnd);
    const store = fs.readFileSync(
        path.join(adminRoot, 'wwwroot/js/Admin/store.js'),
        'utf8');

    assert.ok(sidebarStart >= 0);
    assert.ok(scrollbarEnd >= 0);
    assert.ok(footerStart > scrollbarEnd);
    assert.match(sidebar, /admin-nav-account[\s\S]*Admin\.Layout\.Account/);
    assert.match(sidebar, /admin-nav-help[\s\S]*ncf-doc-help/);
    assert.match(sidebar, /visible-change="Store\.commit\('setAccountMenuVisible', \$event\)"/);
    assert.match(sidebar, /Store\.state\.accountMenuVisible \? 'el-icon-arrow-down[\s\S]*: 'el-icon-arrow-up/);
    assert.match(store, /accountMenuVisible: false/);
    assert.match(store, /setAccountMenuVisible\(state, data\)[\s\S]*state\.accountMenuVisible = data/);
    assert.match(layout, /placeholder="@AR\["Admin\.Nav\.Search"\]"/);
    assert.doesNotMatch(header, /header-account|ncf-doc-help-header/);
});

test('standalone help does not repeat Vue layout styles', function () {
    const partial = fs.readFileSync(
        path.join(adminRoot, 'Areas/Admin/Pages/Shared/_DocHelpStandalone.cshtml'),
        'utf8');

    assert.match(partial, /isVueAdminLayout/);
    assert.match(partial, /if \(!isVueAdminLayout\)/);
});
