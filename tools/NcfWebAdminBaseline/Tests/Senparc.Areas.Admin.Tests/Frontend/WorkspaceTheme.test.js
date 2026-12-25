const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');

test('shared dark theme covers Workspace neutral surfaces', function () {
    const theme = fs.readFileSync(
        path.join(admin, 'wwwroot/css/Admin/Shared/AdminTheme.css'),
        'utf8');

    for (const selector of [
        '.workspace-shell',
        'ws-metric',
        'ws-card',
        'ws-create',
        'ws-empty',
        'ws-guide',
        'ws-note',
        'ws-upload-toast',
        'ws-card-figures div'
    ]) {
        assert.match(theme, new RegExp(selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')));
    }
    assert.match(theme, /--admin-theme="dark"[\s\S]*\.workspace-shell \.ws-card\.is-other[\s\S]*#302a22/);
});
