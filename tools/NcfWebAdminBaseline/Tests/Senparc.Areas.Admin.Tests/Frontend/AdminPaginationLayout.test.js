const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const repoRoot = path.resolve(__dirname, '../../../../../');
const aiKernelPages = [
    'AIKernel',
    'AITokenMonitor',
    'AIVector'
];
const standardLayout = 'total, sizes, prev, pager, next, jumper';

test('AIKernel list footers show totals with the shared full pagination controls', function () {
    for (const pageName of aiKernelPages) {
        const page = fs.readFileSync(
            path.join(repoRoot, 'src/Extensions/Senparc.Xncf.AIKernel/Areas/Admin/Pages', pageName, 'Index.cshtml'),
            'utf8');

        assert.match(page, new RegExp(`layout="${standardLayout}"`), pageName);
        assert.match(page, /:total="total"/, pageName);
        assert.doesNotMatch(page, /style="margin-top:\s*20px"/, pageName);
    }
});

test('shared pagination footers use consistent alignment and responsive spacing', function () {
    const layout = fs.readFileSync(
        path.join(repoRoot, 'tools/NcfWebAdminBaseline/Senparc.Areas.Admin/wwwroot/css/Admin/Shared/layout.css'),
        'utf8');

    assert.match(layout, /\.pagination-container\s*\{[^}]*justify-content:\s*flex-end/s);
    assert.match(layout, /\.pagination-container\s*\{[^}]*padding:\s*14px 16px/s);
    assert.match(layout, /@media \(max-width: 767px\)[\s\S]*?\.pagination-container\s*\{[^}]*justify-content:\s*center/s);
});
