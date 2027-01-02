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

test('user management can blacklist, unblacklist, and open the dedicated blacklist page', () => {
    const page = readPage('WeixinUser/Index.cshtml');
    assert.match(page, /BlacklistAjax/);
    assert.match(page, /SyncBlacklistAjax/);
    assert.match(page, /applyBlacklist\(false\)/);
    assert.match(page, /applyBlacklist\(true\)/);
    assert.match(page, /blacklistPageUrl/);
    assert.match(page, /filters\.blacklisted/);
    assert.match(page, /isBlacklisted/);
});

test('dedicated blacklist page can sync, load remote list, and batch unblacklist', () => {
    const page = readPage('Blacklist/Index.cshtml');
    assert.match(page, /handler=ListAjax/);
    assert.match(page, /handler=SyncAjax/);
    assert.match(page, /handler=ApplyAjax/);
    assert.match(page, /applyOpenIds\(true\)/);
    assert.match(page, /Blacklist\.Remove/);
    assert.match(page, /remote=true/);
    assert.match(page, /readError\(error\)/);
    assert.match(page, /response\.data/);
});

test('customer service page unwraps KF ajax payloads and can load chat messages', () => {
    const page = readPage('CustomerService/Index.cshtml');
    assert.match(page, /kfBody\(response\)/);
    assert.match(page, /handler=KfAjax/);
    assert.match(page, /handler=KfMessagesAjax/);
    assert.match(page, /body\.data/);
});

test('operations and oauth pages expose preview, delete, speed, and short URL actions', () => {
    const operations = readPage('Operations/Index.cshtml');
    const oauth = readPage('OAuth.cshtml');
    assert.match(operations, /PreviewGroupAjax/);
    assert.match(operations, /DeleteGroupAjax/);
    assert.match(operations, /GroupSpeedAjax/);
    assert.match(oauth, /ShortUrlAjax/);
});

test('operations page can manage template industry, add, delete, and remote auto-reply', () => {
    const page = readPage('Operations/Index.cshtml');
    assert.match(page, /TemplateIndustryAjax/);
    assert.match(page, /SetTemplateIndustryAjax/);
    assert.match(page, /AddTemplateAjax/);
    assert.match(page, /DeleteTemplateAjax/);
    assert.match(page, /RemoteAutoReplyAjax/);
});

test('customer service page can upload KF avatar and query session state', () => {
    const page = readPage('CustomerService/Index.cshtml');
    assert.match(page, /KfHeadimgAjax/);
    assert.match(page, /KfSessionStateAjax/);
});

test('menu page can list, create, match, and delete personalized menus', () => {
    const page = readPage('Menu.cshtml');
    assert.match(page, /ConditionalMenusAjax/);
    assert.match(page, /CreateConditionalAjax/);
    assert.match(page, /DeleteConditionalAjax/);
    assert.match(page, /TryMatchAjax/);
});

test('official account page can load WeChat callback IPs and clear API quota', () => {
    const page = readPage('MpAccount/Index.cshtml');
    assert.match(page, /CallbackIpsAjax/);
    assert.match(page, /ClearQuotaAjax/);
    assert.match(page, /ApiDomainIpsAjax/);
    assert.match(page, /CallbackCheckAjax/);
});

test('operations page can manage official-account subscribe templates and send notices', () => {
    const page = readPage('Operations/Index.cshtml');
    assert.match(page, /SubscribeTemplatesAjax/);
    assert.match(page, /SubscribeLibraryAjax/);
    assert.match(page, /SubscribeKeywordsAjax/);
    assert.match(page, /InstallSubscribeAjax/);
    assert.match(page, /DeleteSubscribeAjax/);
    assert.match(page, /SendSubscribeAjax/);
});

test('media page can upload and download temporary official-account media', () => {
    const page = readPage('Media/Index.cshtml');
    assert.match(page, /UploadTemporaryAjax/);
    assert.match(page, /DownloadTemporaryAjax/);
});
