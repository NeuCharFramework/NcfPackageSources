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
    assert.match(styles, /html\.ncf-admin-embedded \.admin-header/);
    assert.match(styles, /\.ncf-admin-embedded \.admin-header/);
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
