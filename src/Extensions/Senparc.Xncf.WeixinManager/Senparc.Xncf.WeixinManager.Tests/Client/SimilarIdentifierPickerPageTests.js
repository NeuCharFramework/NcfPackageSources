'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { test } = require('node:test');

const pageRoot = path.resolve(__dirname,
    '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager');

function readPage(relativePath) {
    return fs.readFileSync(path.join(pageRoot, relativePath), 'utf8');
}

const pickerScripts = readPage('_WeixinPickerScripts.cshtml');
const paymentDialog = readPage('_WeixinPaymentPickerDialog.cshtml');
const memberDialog = readPage('_WeixinWorkMemberPickerDialog.cshtml');
const contactDialog = readPage('_WeixinWorkContactPickerDialog.cshtml');

test('menu media_id can be chosen from the reusable media picker', () => {
    const page = readPage('Menu.cshtml') + pickerScripts + readPage('_WeixinMediaPickerDialog.cshtml');
    assert.match(page, /openMediaPicker\('menu'\)/);
    assert.match(page, /_WeixinMediaPickerDialog/);
    assert.match(page, /MaterialsAjax/);
    assert.match(page, /selected\.media_id/);
});

test('payment order and refund forms can search local payment records', () => {
    const orders = readPage('Payment/Orders.cshtml') + pickerScripts + paymentDialog;
    const refunds = readPage('Payment/Refunds.cshtml') + pickerScripts + paymentDialog;
    const apiV3 = readPage('Payment/ApiV3.cshtml') + pickerScripts + paymentDialog;
    for (const page of [orders, refunds, apiV3]) {
        assert.match(page, /openPaymentPicker/);
        assert.match(page, /PaymentsAjax/);
        assert.match(page, /paymentPickerKeyword/);
    }
});

test('work weixin forms can search members and external contacts', () => {
    const tags = readPage('WorkWeixin/CustomerTags.cshtml') + pickerScripts + memberDialog + contactDialog;
    const customerService = readPage('WorkWeixin/CustomerService.cshtml') + pickerScripts + memberDialog + contactDialog;
    const inventory = readPage('WorkWeixin/Inventory.cshtml') + pickerScripts + memberDialog;
    assert.match(tags, /openWorkMemberPicker\('ownerUserId'\)/);
    assert.match(tags, /openWorkContactPicker\('externalUserId'\)/);
    assert.match(customerService, /openWorkMemberPicker\('servicerUserId'\)/);
    assert.match(customerService, /openWorkContactPicker/);
    assert.match(inventory, /openWorkMemberPicker\('userId'\)/);
    assert.match(pickerScripts, /MembersAjax/);
    assert.match(pickerScripts, /ContactsAjax/);
    assert.match(memberDialog, /workMemberPickerKeyword/);
});
