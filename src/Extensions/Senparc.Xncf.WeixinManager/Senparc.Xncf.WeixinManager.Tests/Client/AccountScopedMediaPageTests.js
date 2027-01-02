'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const { test } = require('node:test');

function createPageModel(relativePath, pageName, replaceJsonExpressions = false, postResponse = { data: { success: true, data: {} } }) {
    const pagePath = path.resolve(__dirname, relativePath);
    const page = fs.readFileSync(pagePath, 'utf8');
    let script = [...page.matchAll(/<script>\s*([\s\S]*?)<\/script>/g)]
        .find(item => item[1].includes('new Vue'))[1]
        .replace(/@Model\.AccountId/g, '2')
        .replace(/@Model\.Uid/g, '1')
        .replace(new RegExp(`@Url\\.Page\\("${pageName}"\\)`, 'g'), '/page');
    if (replaceJsonExpressions) {
        script = script
            .replace(/@Html\.Raw\(System\.Text\.Json\.JsonSerializer\.Serialize\(Model\.Items,[\s\S]*?JsonSerializerDefaults\.Web\)\)\)/g, '[]')
            .replace(/@Html\.Raw\(System\.Text\.Json\.JsonSerializer\.Serialize\(Model\.Error \?\? ""\)\)/g, '""')
            .replace(/@Html\.Raw\(System\.Text\.Json\.JsonSerializer\.Serialize\(Model\.Message \?\? ""\)\)/g, '""')
            .replace(/@Url\.Page\("Article\/Edit"\)/g, '/article');
    }

    let options;
    const pending = [];
    vm.runInNewContext(script, {
        Vue: function (config) { options = config; },
        service: {
            get: url => new Promise(resolve => pending.push({ url, resolve })),
            post: async () => postResponse
        },
        ncfST: key => key,
        window: { location: { href: 'https://example.test/page' } },
        FormData: class { append() {} }
    });
    const model = Object.assign(options.data, options.methods);
    return { page, model, pending };
}

test('switching Official Account media clears old account data before loading the new account', async () => {
    const { page, model, pending } = createPageModel(
        '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager/Media/Index.cshtml',
        'Index');
    model.items = [{ mediaId: 'old-account-media' }];
    model.counts = { image: 1 };
    model.total = 1;
    model.accountId = 3;

    const load = model.changeAccount();

    assert.equal(model.items.length, 0);
    assert.equal(model.total, 0);
    assert.match(page, /:disabled="loading \|\| uploading \|\| uploadingTemporary"/);
    pending[0].resolve({ data: { data: { items: [{ mediaId: 'new-account-media' }], counts: {}, total: 1 } } });
    await load;
    assert.equal(model.items[0].mediaId, 'new-account-media');
});

test('media page displays locally cached items when the remote inventory is unavailable', async () => {
    const { page, model, pending } = createPageModel(
        '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager/Media/Index.cshtml',
        'Index');

    const load = model.loadData();
    pending[0].resolve({
        data: {
            data: {
                items: [{ mediaId: 'cached-media', syncState: 'local-fallback' }],
                counts: { image: 1 },
                total: 1,
                remoteAvailable: false,
                remoteError: 'quota exhausted'
            }
        }
    });
    await load;

    assert.equal(model.items[0].mediaId, 'cached-media');
    assert.equal(model.remoteAvailable, false);
    assert.equal(model.remoteError, 'quota exhausted');
    assert.match(page, /Media\.RemoteUnavailable/);
    assert.match(page, /syncState === 'local-fallback'/);
});

test('successfully uploaded media remains marked synced when the follow-up inventory uses local fallback', async () => {
    const { model, pending } = createPageModel(
        '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager/Media/Index.cshtml',
        'Index',
        false,
        { data: { success: true, data: { id: 42, mediaId: 'uploaded-media' } } });
    model.page = 3;
    const upload = model.uploadFile({
        target: {
            files: [{ name: 'uploaded.png' }],
            value: 'uploaded.png'
        }
    });
    await Promise.resolve();
    assert.equal(model.page, 1);
    assert.equal(pending.length, 0);
    await upload;
    assert.equal(model.items[0].mediaId, 'uploaded-media');
    assert.equal(model.items[0].syncState, 'synced');
    assert.equal(model.mediaType, 'image');

    const refresh = model.loadData();
    pending[0].resolve({
        data: {
            data: {
                items: [{ localId: 42, mediaId: 'uploaded-media', syncState: 'local-fallback' }],
                counts: { image: 1 },
                total: 1,
                remoteAvailable: false,
                remoteError: 'quota exhausted'
            }
        }
    });

    await refresh;

    assert.equal(model.items[0].syncState, 'synced');
    assert.equal(model.confirmedUploads['2:uploaded-media'], true);
});

test('temporary media upload returns an ID without adding it to the permanent inventory', async () => {
    const { page, model, pending } = createPageModel(
        '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager/Media/Index.cshtml',
        'Index',
        false,
        { data: { success: true, data: { mediaId: 'temporary-media' } } });
    model.$message = { success() {}, error() {} };
    const upload = model.uploadTemporary({
        target: {
            files: [{ name: 'temporary.png' }],
            value: 'temporary.png'
        }
    });

    await upload;

    assert.equal(model.temporaryUploadedId, 'temporary-media');
    assert.equal(pending.length, 0);
    assert.equal(model.items.length, 0);
    assert.match(page, /ncfST\('Media\.TemporaryHint'\)/);
});

test('switching Official Account drafts hides previous account items before loading', async () => {
    const { page, model, pending } = createPageModel(
        '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager/Draft.cshtml',
        'Draft',
        true);
    model.items = [{ media_id: 'old-account-draft' }];
    model.accountId = 3;

    const load = model.changeAccount();

    assert.equal(model.items.length, 0);
    assert.match(page, /:disabled="loading \|\| !!deletingId \|\| !!editingId"/);
    pending[0].resolve({ data: { success: true, data: { items: [{ media_id: 'new-account-draft' }] } } });
    await load;
    assert.equal(model.items[0].media_id, 'new-account-draft');
});
