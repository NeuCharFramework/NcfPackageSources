const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');

test('legacy XNCF start menus recover their persisted module UID before menu matching', function () {
    const pageModel = fs.readFileSync(
        path.join(admin, 'Areas/Admin/Pages/Index.cshtml.cs'),
        'utf8');

    assert.match(pageModel, /GetFullListAsync\(z => true\)/);
    assert.match(pageModel, /moduleUidsByMenuId/);
    assert.match(pageModel, /IsXncfModuleStartUrl\(item\.Url\)/);
    assert.match(pageModel, /AppendModuleUid\(item\.Url, storedModuleUid\)/);
});

test('module detail requests do not send an undefined UID and handle a missing module response', function () {
    const pageModel = fs.readFileSync(
        path.join(admin, 'Areas/Admin/Pages/XncfModule/Start.cshtml.cs'),
        'utf8');
    const script = fs.readFileSync(
        path.join(admin, 'wwwroot/js/Admin/Pages/XncfModule/start.js'),
        'utf8');

    assert.match(pageModel, /return BadRequest\(new[\s\S]*Xncf\.ModuleIdNotProvided/);
    assert.match(pageModel, /return NotFound\(new[\s\S]*Xncf\.ModuleNotAdded/);
    assert.match(script, /const normalizeUid = value =>/);
    assert.match(script, /return normalizeUid\(params\.get\('uid'\) \|\| params\.get\('moduleUid'\)\)/);
    assert.match(script, /showMessage\(type, message\)/);
    assert.match(script, /typeof messageApi === 'function'/);
    assert.match(script, /window\.ELEMENT && window\.ELEMENT\.Message/);
    assert.doesNotMatch(script, /this\.\$message\.error/);
    assert.doesNotMatch(script, /this\.\$message\.warning/);
    assert.match(script, /if \(!uid\) \{[\s\S]*?ModuleIdNotProvided/);
    assert.match(script, /encodeURIComponent\(uid\)/);
    assert.match(script, /!res\.data\.success \|\| !res\.data\.data/);
    assert.doesNotMatch(script, /window\.top\.Store/);
});
