const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');

test('shared dark theme includes Chat rail and neutral surface coverage', function () {
    const theme = fs.readFileSync(
        path.join(admin, 'wwwroot/css/Admin/Shared/AdminTheme.css'),
        'utf8');

    for (const token of [
        '.admin-chat-container',
        '.chat-message-rail-menu',
        '.message-text table',
        '.chat-workspace-preview',
        '.chat-memory-dialog',
        '.trajectory-dialog',
        '.live-confirmed-output',
        '.live-confirmed-output-trace',
        '.trajectory-output-segment-badge',
        '.chat-entrance-card',
        '.module-selector-list-pane',
        '.selector-module-row',
        '.chat-mention-popover',
        '.chat-command-popover'
    ]) {
        assert.match(theme, new RegExp(token.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')));
    }
    assert.match(theme, /chat-message-rail-menu[\s\S]*background: var\(--chat-surface\)/);
    assert.match(theme, /message-text table[\s\S]*background: var\(--chat-surface\)/);
});
