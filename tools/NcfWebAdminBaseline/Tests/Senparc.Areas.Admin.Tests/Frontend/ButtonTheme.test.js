const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');

test('dark theme defines one button palette and all interaction states', function () {
    const theme = fs.readFileSync(
        path.join(admin, 'wwwroot/css/Admin/Shared/AdminTheme.css'),
        'utf8');

    for (const token of [
        '--admin-button-bg:',
        '--admin-button-bg-hover:',
        '--admin-button-bg-active:',
        '--admin-button-border:',
        '--admin-button-primary:',
        '--admin-button-primary-hover:',
        '--admin-button-primary-active:',
        '.el-button--primary.is-plain',
        '.el-button--success.is-plain',
        '.el-button--warning.is-plain',
        '.el-button--danger.is-plain',
        '.el-button--success',
        '.el-button--warning',
        '.el-button--danger',
        '.el-button--info',
        '.el-button--text',
        '.ncf-table-action-danger',
        ':focus-visible',
        ':active',
        ':disabled',
        '.agents-overview-actions .el-button--primary.is-plain',
        '.admin-chat-container .sidebar-actions .el-button--primary',
        '.admin-chat-container button.sidebar-toggle',
        '.admin-chat-container button.sidebar-tools-trigger',
        '.admin-chat-container button.launcher-toolbar-button',
        '.chat-rich-preview-toolbar button',
        '.chat-context-more',
        '.admin-voice-nav-button'
    ]) {
        assert.match(theme, new RegExp(token.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')));
    }

    assert.match(theme, /background:\s*rgba\(95,\s*125,\s*240,\s*\.24\)[\s\S]*border-color:\s*#7896e4/);
    assert.match(theme, /background-color:\s*#202a3c[\s\S]*cursor:\s*not-allowed/);
    assert.match(theme, /box-shadow:\s*0 0 0 2px rgba\(138, 184, 255, \.18\)/);
});
