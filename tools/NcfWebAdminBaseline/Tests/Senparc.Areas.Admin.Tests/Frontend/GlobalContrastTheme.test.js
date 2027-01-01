const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const root = path.resolve(__dirname, '../../../../..');
const admin = path.join(root, 'tools/NcfWebAdminBaseline/Senparc.Areas.Admin');
const themePath = path.join(admin, 'wwwroot/css/Admin/Shared/AdminTheme.css');

test('dark theme provides global semantic text tiers outside admin-content', function () {
    const theme = fs.readFileSync(themePath, 'utf8');

    for (const selector of [
        'body:not(.ncf-admin-login)',
        '[style*="color:#303133" i]',
        '[style*="color:#606266" i]',
        '[style*="color:#909399" i]',
        '.text-muted',
        '[class*="description"]',
        '[class*="hint"]',
        '[class*="meta"]',
        '.el-form-item__label',
        'small',
        '.page-title',
        '.section-title',
        'table',
        'table thead th',
        'table tbody td',
        '.table-striped tbody tr:nth-of-type(odd)'
    ]) {
        assert.match(theme, new RegExp(selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')));
    }

    assert.match(theme, /color: var\(--admin-text\) !important/);
    assert.match(theme, /color: var\(--admin-text-secondary\) !important/);
    assert.match(theme, /color: var\(--admin-muted\) !important/);
    assert.match(theme, /body:not\(\.ncf-admin-login\)[\s\S]*table thead th[\s\S]*background-color: var\(--admin-surface-muted\) !important/);
    assert.match(theme, /body:not\(\.ncf-admin-login\)[\s\S]*table tbody td[\s\S]*background-color: var\(--admin-surface\) !important/);
});

test('global contrast pass covers representative legacy inline styles', function () {
    const theme = fs.readFileSync(themePath, 'utf8');
    const representativeFiles = [
        'Areas/Admin/Pages/XncfModule/Index.cshtml',
        'Areas/Admin/Pages/Index.cshtml',
        'Areas/Admin/Pages/NeuCharPivot/Pages.cshtml',
        'Areas/Admin/Pages/Looping/Review.cshtml',
        'Areas/Admin/Pages/WeixinClaw/Index.cshtml'
    ].map(file => path.join(admin, file));

    for (const file of representativeFiles) {
        assert.ok(fs.existsSync(file), `Expected representative page: ${file}`);
        const source = fs.readFileSync(file, 'utf8');
        assert.match(source, /color:\s*#(?:303133|606266|909399|667085)/i);
    }

    assert.match(theme, /\[style\*="color:#303133" i\]/);
    assert.match(theme, /\[style\*="color:#606266" i\]/);
    assert.match(theme, /\[style\*="color:#909399" i\]/);
});

test('dark theme keeps alerts and notifications readable across admin pages', function () {
    const theme = fs.readFileSync(themePath, 'utf8');

    for (const selector of [
        '.el-alert',
        '.el-alert--info',
        '.el-alert--success',
        '.el-alert--warning',
        '.el-alert--error',
        '.alert-info',
        '.el-alert__title',
        '.el-notification',
        '.el-message'
    ]) {
        assert.ok(theme.includes(selector), `Expected global dark style for ${selector}`);
    }

    assert.match(theme, /\.el-alert--info[\s\S]*background-color: #203a59 !important/);
    assert.match(theme, /\.el-alert--warning[\s\S]*background-color: #49391f !important/);
});

test('dark theme covers the customer-service chat and AgentsManager legacy surfaces', function () {
    const theme = fs.readFileSync(themePath, 'utf8');

    for (const selector of [
        '.customer-service-messages',
        '.customer-service-message-body',
        '.customer-service-window',
        '.agentsManager-rootTabs',
        '.sidebar-container',
        '.agent-cardBox',
        '.agentDetails-main',
        '.agent-statistics-wrap',
        '.taskrecord-listWrap-item'
    ]) {
        assert.ok(theme.includes(selector), `Expected dark surface style for ${selector}`);
    }

    assert.match(theme, /\.customer-service-messages[\s\S]*background-color: var\(--admin-bg\) !important/);
    assert.match(theme, /\.agentsManager-rootTabs[\s\S]*background-color: var\(--admin-bg\) !important/);
});
