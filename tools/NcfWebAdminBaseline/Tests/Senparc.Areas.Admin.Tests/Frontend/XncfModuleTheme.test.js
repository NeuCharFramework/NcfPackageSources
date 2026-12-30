const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');
const themePath = path.join(admin, 'wwwroot/css/Admin/Shared/AdminTheme.css');
const pagePath = path.join(admin, 'Areas/Admin/Pages/XncfModule/Start.cshtml');

test('dark theme covers every XNCF module detail tab surface and title hierarchy', function () {
    const theme = fs.readFileSync(themePath, 'utf8');
    const page = fs.readFileSync(pagePath, 'utf8');

    for (const selector of [
        '.module-start-shell',
        '.module-header',
        '.module-summary-bar',
        '.module-function-toolbar',
        '.pivot-empty',
        '.pivot-stat-item',
        '.pivot-filter-bar',
        '.pivot-section',
        '.pivot-function-card',
        '.module-insight-card',
        '.module-mode-tabs .el-tabs__item',
        '.pivot-panel-tabs .el-tabs__item',
        '.start-title',
        '.pivot-empty h3',
        '.pivot-toolbar h3',
        '.pivot-section h4'
    ]) {
        assert.match(theme, new RegExp(selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')));
    }

    assert.match(theme, /\.pivot-empty[\s\S]*background:\s*var\(--admin-surface\) !important/);
    assert.match(theme, /\.start-title[\s\S]*color:\s*var\(--admin-text\) !important/);
    assert.match(theme, /\.el-tabs__item\.is-active[\s\S]*color:\s*var\(--admin-link\) !important/);
    assert.match(theme, /\.el-alert--warning[\s\S]*background:\s*#49391f !important/);
    assert.match(page, /name="function"/);
    assert.match(page, /name="pivot"/);
    assert.match(page, /name="virtual-pages"/);
    assert.match(page, /name="capabilities"/);
    assert.match(page, /name="entities"/);

    const moduleStyles = fs.readFileSync(
        path.join(admin, 'wwwroot/css/Admin/XncfModule/XncfModule.css'),
        'utf8'
    );
    assert.match(moduleStyles, /\.module-insight-summary \.el-tag[\s\S]*display:\s*inline-flex/);
    assert.match(moduleStyles, /\.module-insight-summary \.el-tag[\s\S]*align-items:\s*center/);
});
