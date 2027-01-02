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

test('customer service page shows the registered MessageHandler callback URL and safe receive-test steps', () => {
    const page = readPage('CustomerService/Index.cshtml');
    const model = fs.readFileSync(path.join(
        pageRoot,
        'CustomerService/Index.cshtml.cs'), 'utf8');
    const resource = fs.readFileSync(path.resolve(
        __dirname,
        '../../Senparc.Xncf.WeixinManager/Resources/WeixinManagerResource.resx'), 'utf8');

    assert.match(page, /ncf-doc-help topic="weixin\.customer-service"/);
    assert.match(page, /callbackUrl\(\)[\s\S]*?window\.location\.origin \+ '\/WeixinMp\/'[\s\S]*?encodeURIComponent\(account\.name\)[\s\S]*?parameter=/);
    assert.match(page, /<el-input :value="callbackUrl\(\)" readonly>/);
    assert.match(page, /\.customer-service-callback-card \.el-alert\s*\{[^}]*background-color:var\(--admin-surface-muted/);
    assert.match(page, /\.customer-service-callback-url \.el-input-group__append\s*\{[^}]*background-color:var\(--admin-surface-muted/);
    assert.match(page, /\.customer-service-callback-url \.el-input-group__append \.el-button\s*\{[^}]*background:transparent !important/);
    assert.match(page, /RegisteredMessageHandlerNames/);
    assert.match(page, /registeredMessageHandlerNames\.includes\(account\.name\)/);
    assert.match(model, /Register\.MpMessageHandlerNames\.Keys/);
    assert.match(page, /CustomerService\.CallbackStepConfigure/);
    assert.match(page, /CustomerService\.CallbackStepVerify/);
    assert.match(page, /CustomerService\.CallbackStepTest/);
    assert.match(resource, /CustomerService\.CallbackStepTest[\s\S]*?NCF_RECEIVE_TEST/);
    assert.match(page, /CustomerService\.CallbackTestFlow/);
    assert.match(page, /WeixinManager\/MessageHandler\?uid=/);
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

test('customer service desk switches between list and thread in narrow split panes', () => {
    const page = readPage('CustomerService/Index.cshtml');
    assert.match(page, /is-mobile-hidden': !mobileConversationList/);
    assert.match(page, /is-mobile-hidden': mobileConversationList \|\| !selected/);
    assert.match(page, /class="customer-service-mobile-back"/);
    assert.match(page, /showConversationList\(\) \{ this\.mobileConversationList = true; \}/);
    assert.match(page, /selectConversation\(conversation\) \{\s*this\.selected = conversation;\s*this\.mobileConversationList = false;/);
    assert.match(page, /grid-template-columns:minmax\(210px,28%\) minmax\(0,1fr\)/);
    assert.match(page, /@@media \(max-width:800px\)[\s\S]*?grid-template-columns:minmax\(0,1fr\)/);
    assert.match(page, /\.customer-service-conversations\s*\{[^}]*overflow:auto/);
    assert.match(page, /customer-service-compose-row \.el-textarea,[\s\S]*?flex:1 1 100%/);
});

test('user management can open the customer service desk for one follower', () => {
    const page = readPage('WeixinUser/Index.cshtml');
    assert.match(page, /openCustomerService/);
    assert.match(page, /\/Admin\/WeixinManager\/CustomerService/);
    assert.match(page, /CustomerService\.SendMessage/);
});
