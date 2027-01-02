const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const styles = fs.readFileSync(
    path.resolve(__dirname, '../../../Senparc.Areas.Admin/wwwroot/css/Admin/Shared/layout.css'),
    'utf8');

test('Admin footer action and time controls do not shrink or wrap', function () {
    const tools = styles.match(/\.admin-footer-tools\s*\{([^}]+)\}/);
    const action = styles.match(/\.admin-footer-action\s*\{([^}]+)\}/);
    const time = styles.match(/\.admin-footer-time\s*\{([^}]+)\}/);

    assert.ok(tools);
    assert.match(tools[1], /flex:\s*0 0 auto/);
    assert.match(tools[1], /white-space:\s*nowrap/);
    assert.ok(action);
    assert.match(action[1], /flex:\s*0 0 auto/);
    assert.match(action[1], /white-space:\s*nowrap/);
    assert.ok(time);
    assert.match(time[1], /flex:\s*0 0 auto/);
    assert.match(time[1], /white-space:\s*nowrap/);
});

test('Admin footer preference labels hide before they crowd the time and controls', function () {
    assert.match(
        styles,
        /@media\s*\(max-width:\s*1600px\)\s*\{\s*\.admin-footer-preference-label\s*\{\s*display:\s*none;/);
});
