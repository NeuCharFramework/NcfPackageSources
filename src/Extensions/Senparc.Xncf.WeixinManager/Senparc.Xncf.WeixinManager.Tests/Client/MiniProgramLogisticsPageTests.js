'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const { test } = require('node:test');

const pagePath = path.resolve(__dirname,
    '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager/MiniProgram/Logistics.cshtml');
const page = fs.readFileSync(pagePath, 'utf8');

function harness() {
    const scripts = [...page.matchAll(/<script>\s*([\s\S]*?)<\/script>/g)];
    const script = scripts.find(item => item[1].includes('new Vue'))[1]
        .replace(/const operations = @Html.Raw\([\s\S]*?\);/,
            "const operations = [{Name:'CreateOrder', IsWrite:true}, {Name:'CancelOrder', Reference:'order_id', Code:'delivery_id', Extra:'openid', IsWrite:true}, {Name:'BindAccounts'}];")
        .replace(/@\(Model\.Accounts\.Count > 0 \? "true" : "false"\)/g, 'true')
        .replace(/@Model\.\w+/g, '7')
        .replace(/@Url.Page\("Logistics"\)/g, '/logistics');
    let options;
    const requests = [];
    vm.runInNewContext(script, {
        Vue: function (config) { options = config; },
        service: {
            post(url, payload) {
                requests.push({ url, payload });
                return Promise.resolve({ data: { success: true, data: { summary: { orderId: 'merchant-1' } } } });
            }
        },
        ncfST: key => key
    });
    const model = Object.assign(options.data, options.methods);
    for (const [name, getter] of Object.entries(options.computed))
        Object.defineProperty(model, name, { get: getter });
    return { model, requests };
}

test('delivery order creation requires typing the exact order ID and posts explicit confirmation', async () => {
    const { model, requests } = harness();
    model.operation = 'CreateOrder';
    model.order.orderId = 'merchant-1';
    model.order.openId = 'openid-1';
    model.order.deliveryId = 'provider-1';
    model.order.businessId = 'business-1';
    model.confirmation = 'different';
    assert.equal(model.canQuery, true);
    assert.equal(model.submit(), undefined);
    assert.equal(requests.length, 0);

    model.confirmation = 'merchant-1';
    await model.submit();
    assert.equal(requests.length, 1);
    assert.equal(requests[0].payload.operation, 'CreateOrder');
    assert.equal(requests[0].payload.confirmed, true);
    assert.equal(requests[0].payload.confirmation, 'merchant-1');
    assert.equal(requests[0].payload.order.orderId, 'merchant-1');
});

test('switching away from order creation clears sensitive draft values', () => {
    const { model, requests } = harness();
    model.operation = 'CreateOrder';
    model.order.receiver.mobile = '13900139000';
    model.confirmation = 'merchant-1';
    model.resetFields();
    assert.equal(model.order.receiver.mobile, '');
    assert.equal(model.confirmation, '');
    assert.equal(requests.length, 0);
});

test('cancellation requires the exact order ID and sends no order-create payload', async () => {
    const { model, requests } = harness();
    model.operation = 'CancelOrder';
    model.reference = 'merchant-1';
    model.code = 'provider-1';
    model.extra = 'openid-1';
    model.confirmation = 'wrong';
    assert.equal(model.submit(), undefined);
    assert.equal(requests.length, 0);

    model.confirmation = 'merchant-1';
    await model.submit();
    assert.equal(requests.length, 1);
    assert.equal(requests[0].payload.operation, 'CancelOrder');
    assert.equal(requests[0].payload.confirmed, true);
    assert.equal(requests[0].payload.confirmation, 'merchant-1');
    assert.equal(requests[0].payload.order, null);
});
