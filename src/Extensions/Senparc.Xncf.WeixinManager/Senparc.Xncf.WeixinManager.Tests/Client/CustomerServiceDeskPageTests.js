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

test('customer service desk can start a chat with any synced follower', () => {
    const page = readPage('CustomerService/Index.cshtml');
    const picker = readPage('_WeixinPickerScripts.cshtml');
    assert.match(page, /handler=StartAjax/);
    assert.match(page, /openUserPicker\('customer-service'/);
    assert.match(page, /CustomerService\.StartConversation/);
    assert.match(page, /customer-service-list-actions/);
    assert.match(page, /el-collapse/);
    assert.match(page, /CustomerService\.WindowHint/);
    assert.match(page, /conversation\.nickName/);
    assert.match(page, /formatTime\(conversation\.lastMessageAt\)/);
    assert.match(page, /_WeixinUserPickerDialog/);
    assert.match(picker, /customer-service/);
    assert.match(picker, /startConversation/);
});

test('background customer service polling refreshes without blocking the conversation thread', () => {
    const page = readPage('CustomerService/Index.cshtml');
    assert.match(page, /v-if="syncing"[^>]*role="status"[\s\S]*CustomerService\.Syncing/);
    assert.match(page, /\.customer-service-sync-indicator\s*\{[^}]*position:\s*absolute/);
    assert.match(page, /if \(silent && \(this\.syncing \|\| this\.loading\)\) return Promise\.resolve\(\)/);
    assert.match(page, /else this\.syncing = true/);
    assert.match(page, /return this\.loadThread\(this\.selected,\s*silent\)/);
    assert.match(page, /loadThread\(conversation,\s*silent\)/);
    assert.match(page, /if \(!silent\) this\.threadLoading = true/);
    assert.match(page, /if \(!silent\) this\.threadLoading = false/);
});

test('user management can open the customer service desk for one follower', () => {
    const page = readPage('WeixinUser/Index.cshtml');
    assert.match(page, /openCustomerService/);
    assert.match(page, /\/Admin\/WeixinManager\/CustomerService/);
    assert.match(page, /CustomerService\.SendMessage/);
});
