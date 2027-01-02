const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const siteRoot = path.resolve(__dirname, '../../../');
const admin = path.join(siteRoot, 'Senparc.Areas.Admin');

test('embedded Admin layouts mark iframe documents before mounting and hide duplicate chrome', function () {
    const layout = fs.readFileSync(
        path.join(admin, 'Areas/Admin/Pages/Shared/_Layout_Vue.cshtml'),
        'utf8');
    const styles = fs.readFileSync(
        path.join(admin, 'wwwroot/css/Admin/Shared/layout.css'),
        'utf8');

    assert.match(layout, /params\.get\('embedded'\) === '1' \|\| params\.get\('ncfTab'\) === '1'/);
    assert.match(layout, /documentElement\.classList\.add\('ncf-admin-embedded'\)/);
    assert.match(layout, /var isEmbedded =[\s\S]*\|\| isTabFrame;/);
    assert.match(layout, /<div id="app" @\(!isEmbedded \? "v-cloak" : null\)/);
    assert.match(layout, /<div class="ifram-wrapper ncf-admin-page-pending" @\(!isEmbedded \? null : "v-cloak"\)/);
    assert.match(layout, /hasMountedVue/);
    assert.doesNotMatch(layout, /embeddedAdminContent\.removeAttribute\('v-cloak'\)/);
    assert.match(styles, /html\.ncf-admin-embedded \.admin-header/);
    assert.match(styles, /\.ncf-admin-embedded \.admin-header/);
    const firstContentRule = styles.match(
        /\.ncf-admin-tabbed\.ncf-admin-embedded \.admin-content > \.ifram-wrapper > :first-of-type[^{]+/);
    assert.ok(firstContentRule);
    for (const helperRoot of [
        ':not(.ncf-doc-help-button)',
        ':not(.ncf-doc-help-group)',
        ':not(.ncf-doc-help-standalone)',
        ':not([data-ncf-doc-help-root])'
    ]) {
        assert.ok(firstContentRule[0].includes(helperRoot), helperRoot);
    }
});

test('Admin tab refresh remains available on the home tab and reloads the shell', function () {
    const layout = fs.readFileSync(
        path.join(admin, 'Areas/Admin/Pages/Shared/_Layout_Vue.cshtml'),
        'utf8');
    const tabs = fs.readFileSync(
        path.join(admin, 'wwwroot/js/Admin/Shared/AdminTabs.js'),
        'utf8');
    const refreshButton = layout.match(
        /<button[^>]*ncfRefreshActiveAdminTab[\s\S]*?<\/button>/);

    assert.ok(refreshButton);
    assert.doesNotMatch(refreshButton[0], /v-if=/);
    assert.match(tabs, /if \(tabId === current\.shellId\) \{[\s\S]*?root\.location\.reload\(\)/);
});

test('embedded Admin documents reuse the parent menu instead of requesting it', function () {
    const navMenu = fs.readFileSync(
        path.join(admin, 'wwwroot/js/Admin/navMenu.js'),
        'utf8');
    const voiceNavigation = fs.readFileSync(
        path.join(admin, 'wwwroot/js/Admin/Shared/VoiceNavigation.js'),
        'utf8');

    assert.match(navMenu, /function isEmbeddedAdminDocument\(\)/);
    assert.match(navMenu, /if \(isEmbeddedAdminDocument\(\)\) \{[\s\S]*?return Promise\.resolve\(\);/);
    assert.match(navMenu, /if \(navMenuRequest\) \{\s*return navMenuRequest;/);
    assert.match(voiceNavigation, /if \(window\.top !== window\) \{\s*return Promise\.resolve\(currentMenus\(\)\);/);
});

test('embedded admin pages without navMenu.js can still delegate menu refresh to the shell', function () {
    const layout = fs.readFileSync(
        path.join(admin, 'Areas/Admin/Pages/Shared/_Layout_Vue.cshtml'),
        'utf8');
    const globalScript = fs.readFileSync(
        path.join(admin, 'wwwroot/js/Admin/global.js'),
        'utf8');

    assert.match(layout, /<script src="~\/js\/Admin\/global\.js" asp-append-version="true"><\/script>/);
    assert.match(globalScript, /window\.ncfRefreshAdminMenu = function/);
    assert.match(globalScript, /window\.top\.ncfRefreshAdminMenu/);
});

test('Chat content keeps Vue templates hidden until its app mounts', function () {
    const chatPage = fs.readFileSync(
        path.resolve(
            siteRoot,
            '../../src/Extensions/Senparc.Xncf.NeuCharChat/Areas/Admin/Pages/NeuCharChat/Chat.cshtml'),
        'utf8');
    const chatScript = fs.readFileSync(
        path.resolve(
            siteRoot,
            '../../src/Extensions/Senparc.Xncf.NeuCharChat/wwwroot/js/Admin/Pages/NeuCharChat/Chat.js'),
        'utf8');

    assert.match(chatPage, /class="admin-chat-container" v-cloak/);
    assert.ok(chatScript.includes("querySelector('.admin-chat-container[v-cloak]')"));
    assert.ok(chatScript.includes("chatRoot.removeAttribute('v-cloak')"));
});
