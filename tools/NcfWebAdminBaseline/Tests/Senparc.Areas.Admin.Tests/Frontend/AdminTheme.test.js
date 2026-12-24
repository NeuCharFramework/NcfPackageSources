const assert = require('node:assert/strict');
const test = require('node:test');
const theme = require('../../../Senparc.Areas.Admin/wwwroot/js/Admin/Shared/AdminTheme.js');

test('theme preferences normalize to system, light, or dark', function () {
    assert.equal(theme.normalizePreference('dark'), 'dark');
    assert.equal(theme.normalizePreference('LIGHT'), 'light');
    assert.equal(theme.normalizePreference('unknown'), 'system');
});

test('system preference resolves from the operating system while explicit choices win', function () {
    assert.equal(theme.resolveTheme('system', true), 'dark');
    assert.equal(theme.resolveTheme('system', false), 'light');
    assert.equal(theme.resolveTheme('light', true), 'light');
    assert.equal(theme.resolveTheme('dark', false), 'dark');
});
