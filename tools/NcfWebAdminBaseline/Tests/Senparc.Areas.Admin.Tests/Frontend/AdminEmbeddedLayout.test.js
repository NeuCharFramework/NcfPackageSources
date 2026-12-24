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
