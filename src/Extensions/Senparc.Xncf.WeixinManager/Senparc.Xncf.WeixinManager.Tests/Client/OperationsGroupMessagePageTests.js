'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { test } = require('node:test');

const pageRoot = path.resolve(__dirname,
    '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager');
const page = fs.readFileSync(path.join(pageRoot, 'Operations/Index.cshtml'), 'utf8')
    + fs.readFileSync(path.join(pageRoot, '_WeixinPickerScripts.cshtml'), 'utf8')
    + fs.readFileSync(path.join(pageRoot, '_WeixinMediaPickerDialog.cshtml'), 'utf8')
    + fs.readFileSync(path.join(pageRoot, '_WeixinUserPickerDialog.cshtml'), 'utf8')
    + fs.readFileSync(path.join(pageRoot, '_WeixinTagPickerDialog.cshtml'), 'utf8');

test('group message log shows submitted or created time', () => {
    assert.match(page, /ncfST\('Audit.Time'\)/);
    assert.match(page, /formatTime\(scope\.row\.submittedAt \|\| scope\.row\.addTime\)/);
});

test('group message form can pick mediaId from the media library', () => {
    assert.match(page, /Operations\.SelectMedia/);
    assert.match(page, /MaterialsAjax/);
    assert.match(page, /useGroupMedia/);
    assert.match(page, /Operations\.MediaPickerHint/);
});

test('operations forms can search account users and tags instead of only typing IDs', () => {
    assert.match(page, /openUserPicker\('template', false\)/);
    assert.match(page, /openUserPicker\('group', true\)/);
    assert.match(page, /openTagPicker/);
    assert.match(page, /UsersAjax/);
    assert.match(page, /userPickerKeyword/);
});

test('group message submit treats a failed task as an error', () => {
    assert.match(page, /body\.data\.status === 'failed'/);
    assert.match(page, /Operations\.GroupSubmitted/);
});

test('template form fills fields from the selected private template', () => {
    assert.match(page, /applySelectedTemplate/);
    assert.match(page, /Operations\.TemplateFieldRequired/);
    assert.match(page, /selected\.fields/);
});
