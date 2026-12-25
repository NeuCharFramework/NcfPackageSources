const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const siteRoot = path.resolve(__dirname, '../../../');

test('public homepage Admin link uses the stable Admin shell route', function () {
    const layout = fs.readFileSync(
        path.join(siteRoot, 'Senparc.Web/Pages/Shared/_Layout.cshtml'),
        'utf8');
    const areas = fs.readFileSync(
        path.resolve(siteRoot, '../../src/Extensions/System/Senparc.Xncf.AreasBase/AreaRegister.cs'),
        'utf8');

    assert.match(
        layout,
        /<a class="nav-link text-dark" asp-area="Admin" asp-page="\/Index">@SR\["Nav\.AdminLogin"\]<\/a>/);
    assert.match(areas, /builder\.AddApplicationPart\(register\.GetType\(\)\.Assembly\)/);
});
