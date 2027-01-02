'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const { test } = require('node:test');

const pagePath = path.resolve(__dirname,
    '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager/Payment/Queries.cshtml');
const page = fs.readFileSync(pagePath, 'utf8');

function createPageModel() {
    const script = [...page.matchAll(/<script>\s*([\s\S]*?)<\/script>/g)]
        .find(item => item[1].includes('new Vue'))[1]
        .replace(/@Url\.Page\("Queries"\)/g, '/queries')
        .replace(/@Model\.Uid/g, '1')
        .replace(/@Model\.AccountId/g, '2')
        .replace(/@\(Model\.Accounts\.Length > 0 \? "true" : "false"\)/g, 'true');
    let options;
    vm.runInNewContext(script, {
        Vue: function (config) { options = config; },
        service: { post: async () => ({ data: { success: true, data: {} } }) },
        ncfST: key => key
    });
    return Object.assign(options.data, options.methods);
}

test('switching payment accounts clears every result and is blocked during in-flight queries', () => {
    const model = createPageModel();
    model.redPackResult = { status: 'SUCCESS' };
    model.customsResult = { transactionId: 'old-account-transaction' };
    model.profitResult = { outOrderNo: 'old-account-order' };

    model.clearQueryResults();

    assert.equal(model.redPackResult, null);
    assert.equal(model.customsResult, null);
    assert.equal(model.profitResult, null);
    assert.match(page, /:disabled="redPackLoading \|\| customsLoading \|\| profitLoading"/);
});
