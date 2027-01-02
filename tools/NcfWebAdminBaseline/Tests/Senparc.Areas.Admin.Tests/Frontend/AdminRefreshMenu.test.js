const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');

test('embedded admin pages still expose ncfRefreshAdminMenu through global.js', function () {
    const layout = fs.readFileSync(
        path.join(admin, 'Areas/Admin/Pages/Shared/_Layout_Vue.cshtml'),
        'utf8');
    const globalScript = fs.readFileSync(
        path.join(admin, 'wwwroot/js/Admin/global.js'),
        'utf8');
    const navMenu = fs.readFileSync(
        path.join(admin, 'wwwroot/js/Admin/navMenu.js'),
        'utf8');

    assert.match(layout, /<script src="~\/js\/Admin\/global\.js" asp-append-version="true"><\/script>/);
    assert.match(layout, /if \(loadEmbeddedAdminTabs\)[\s\S]*?navMenu\.js/);
    assert.match(globalScript, /window\.ncfRefreshAdminMenu = function/);
    assert.match(globalScript, /window\.top\.ncfRefreshAdminMenu/);
    assert.match(navMenu, /window\.ncfRefreshAdminMenu = function/);
});

test('XNCF module start state changes refresh the menu before reloading the page', function () {
    const script = fs.readFileSync(
        path.join(admin, 'wwwroot/js/Admin/Pages/XncfModule/start.js'),
        'utf8');

    assert.match(script, /async updataState\(state\)[\s\S]*handler=ChangeState/);
    assert.match(script, /await window\.ncfRefreshAdminMenu\(\)/);
    assert.match(script, /window\.location\.reload\(\)/);
    assert.match(script, /async handleDelete\(\)[\s\S]*await window\.ncfRefreshAdminMenu\(\)/);
});