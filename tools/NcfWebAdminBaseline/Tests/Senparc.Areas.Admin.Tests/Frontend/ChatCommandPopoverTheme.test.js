const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');
const themePath = path.join(admin, 'wwwroot/css/Admin/Shared/AdminTheme.css');

test('dark theme covers Chat slash-command popover internals', function () {
    const theme = fs.readFileSync(themePath, 'utf8');

    for (const selector of [
        '.chat-command-popover',
        '.chat-command-option:hover',
        '.chat-command-option.is-active',
        '.chat-command-option strong',
        '.chat-command-option small',
        '.chat-command-option kbd',
        '.chat-command-option mark',
        '.chat-command-module',
        '.chat-command-shortcuts'
    ]) {
        assert.match(theme, new RegExp(selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')));
    }

    assert.match(theme, /\.chat-command-option kbd[\s\S]*background: #273650 !important/);
    assert.match(theme, /\.chat-command-option mark[\s\S]*background: #5b4a1a !important/);
    assert.match(theme, /\.chat-command-option strong[\s\S]*color: #aebeff !important/);
    assert.match(theme, /\.chat-command-option\.is-active[\s\S]*background: #2a3950 !important/);
    assert.match(theme, /\.chat-command-popover[\s\S]*background: var\(--chat-surface\) !important/);
});
