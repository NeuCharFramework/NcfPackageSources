const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

const adminRoot = path.resolve(__dirname, '../../../Senparc.Areas.Admin');

test('Element UI pagination localization interpolates named total values', function () {
    const scripts = fs.readFileSync(
        path.join(adminRoot, 'Areas/Admin/Pages/Shared/_LocalizationScripts.cshtml'),
        'utf8');
    const callbackMatch = scripts.match(
        /window\.ELEMENT\.i18n\((function \(key, options\) \{[\s\S]*?\n {8}\})\);/);

    assert.ok(callbackMatch, 'Expected the Element UI localization callback');
    const translate = vm.runInNewContext(`(${callbackMatch[1]})`, {
        window: {
            ncfT(key) {
                return {
                    'Admin.Pagination.Goto': '前往',
                    'Admin.Pagination.PageSize': '条/页',
                    'Admin.Pagination.Total': '共 {total} 条',
                    'Admin.Pagination.Page': '页'
                }[key];
            }
        }
    });

    assert.equal(translate('el.pagination.total', { total: 17 }), '共 17 条');
    assert.equal(translate('el.pagination.total'), '共 {total} 条');
    assert.equal(translate('el.pagination.pageClassifier'), '页');
    assert.equal(translate('el.pagination.unknown'), null);
});
