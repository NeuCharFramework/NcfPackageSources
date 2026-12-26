const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const adminRoot = path.resolve(__dirname, '../../../Senparc.Areas.Admin');

test('home dashboard data and ECharts load only when the home tab is active', function () {
    const page = fs.readFileSync(
        path.join(adminRoot, 'Areas/Admin/Pages/Index.cshtml'),
        'utf8');
    const script = fs.readFileSync(
        path.join(adminRoot, 'wwwroot/js/Admin/Pages/Index/Index.js'),
        'utf8');

    assert.doesNotMatch(page, /<script src="~\/lib\/echarts\/dist\/echarts\.js"><\/script>/);
    assert.match(page, /NCF_ADMIN_ECHARTS_URL/);
    assert.match(script, /homeDashboardLoaded: false/);
    assert.match(script, /this\.loadHomeDashboard\(\);/);
    assert.match(script, /if \(!this\.homeDashboardActive \|\| this\.homeDashboardLoaded\)/);
    assert.match(script, /this\.ensureEcharts\(\)/);
});

test('embedded admin pages skip shell-only scripts unless they opt into a feature', function () {
    const layout = fs.readFileSync(
        path.join(adminRoot, 'Areas/Admin/Pages/Shared/_Layout_Vue.cshtml'),
        'utf8');

    assert.match(layout, /loadEmbeddedAdminTabs/);
    assert.match(layout, /loadEmbeddedPromptFeatures/);
    assert.match(layout, /if \(!isEmbedded\)[\s\S]*?VoiceNavigation\.js/);
    assert.match(layout, /if \(loadEmbeddedPromptFeatures\)[\s\S]*?PromptReferences\.js/);
    assert.doesNotMatch(layout, /<script src="~\/js\/Admin\/dompurify\.min\.js"><\/script>/);
});

test('standalone help does not repeat Vue layout styles', function () {
    const partial = fs.readFileSync(
        path.join(adminRoot, 'Areas/Admin/Pages/Shared/_DocHelpStandalone.cshtml'),
        'utf8');

    assert.match(partial, /isVueAdminLayout/);
    assert.match(partial, /if \(!isVueAdminLayout\)/);
});
