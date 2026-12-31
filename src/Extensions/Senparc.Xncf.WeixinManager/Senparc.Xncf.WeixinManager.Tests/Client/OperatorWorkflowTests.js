const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const test = require('node:test');

function workbench(page, respond) {
    const file = path.join(__dirname, '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager', page + '.cshtml');
    const scripts = [...fs.readFileSync(file, 'utf8').matchAll(/<script>\s*([\s\S]*?)<\/script>/g)].map(match => match[1]);
    const script = (scripts.find(item => item.includes('new Vue')) || scripts[0])
        .replace(/agentId: @Html.Raw.*?,?$/m, "agentId: '12',")
        .replace(/@Html.Raw\(JsonSerializer.Serialize\(Model.Uid\)\)/g, "'a&b'")
        .replace(/(accounts|items|statuses|checkResults): @Html\.Raw\([^\n]+\),/g, '$1: [],')
        .replace(/(current|message|error|quotaFailed): @Html\.Raw\([^\n]+/g, "$1: '',")
        .replace(/(\w+Labels|loadFailed|platform|status|risk|keyword): @Html\.Raw\([^\n]+\),/g, "$1: '',")
        .replaceAll('@@', '@')
        .replace(/@\(Model.Accounts.Length.*?\)/g, 'true')
        .replace(/@Model\.\w+/g, '7')
        .replace(/@Url.Page\("\w+"\)/g, '/page');
    const requests = [];
    const errors = [];
    let options;
    vm.runInNewContext(script, {
        Vue: function (config) { options = config; },
        service: {
            async get(url) {
                const query = new URL(url, 'https://example.org').searchParams;
                return { data: { success: true, data: await respond(query) } };
            },
            async post(url, payload) {
                const handler = new URL(url, 'https://example.org').searchParams.get('handler');
                requests.push({ handler, payload });
                return { data: { success: true, data: respond(handler) } };
            }
        },
        ncfST: key => key, FormData, TextEncoder, resizeUrl: () => ({}),
        window: {
            WeixinPickerSupport: {
                data: () => ({}),
                methods: {}
            }
        }
    });
    const model = Object.assign(options.data, options.methods, {
        $message: { info() {}, success() {}, error(message) { errors.push(message); } },
        $confirm: async () => true,
        $refs: { refundNumber: { focus() {} }, closeOrderInput: { focus() {} } }
    });
    for (const [key, getter] of Object.entries(options.computed || {}))
        Object.defineProperty(model, key, { get: getter });
    return { model, requests, errors };
}

test('quota checks are explicit, scoped and cleared when the selected account changes', async () => {
    const path = '/cgi-bin/menu/get';
    const { model, requests } = workbench('TokenHealth', () => ({ path, dailyLimit: 10, used: 8, remaining: 2 }));
    model.apply({ current: { id: 8, enabled: true, quotaPaths: [path] } });
    assert.equal(requests.length, 0);
    await Promise.all([model.queryQuota(), model.queryQuota()]);
    assert.equal(requests.length, 1);
    assert.equal(requests[0].handler, 'QuotaAjax');
    assert.equal(requests[0].payload.id, 8);
    assert.equal(requests[0].payload.path, path);
    assert.equal(model.quota.remaining, 2);
    model.apply({ current: { id: 9, enabled: false, quotaPaths: [] } });
    await model.queryQuota();
    assert.equal(requests.length, 1);
    assert.equal(model.quota, null);
});

test('capability links keep the module UID and choose the correct token diagnostics platform', () => {
    const { model } = workbench('Capabilities', () => ({}));
    assert.equal(model.workspaceUrl({ page: 'TokenHealth', platform: 0 }),
        '/Admin/WeixinManager/TokenHealth?uid=a%26b&platform=0');
    assert.equal(model.workspaceUrl({ page: 'MiniProgram/Testers', platform: 4 }),
        '/Admin/WeixinManager/MiniProgram/Testers?uid=a%26b');
});

test('official template lookup fills placeholder fields from the selected template', async () => {
    const { model, requests } = workbench('Operations/Index', handler =>
        handler === 'PrivateTemplatesAjax' ? [{
            templateId: 'T1',
            title: 'Reminder',
            fields: [
                { key: 'first', label: 'first' },
                { key: 'keyword1', label: 'Time' }
            ]
        }] : {});
    model.templateForm.openId = 'recipient';
    await model.loadPrivateTemplates();
    assert.equal(model.privateTemplates[0].templateId, 'T1');
    assert.equal(model.templateForm.templateId, 'T1');
    assert.deepEqual(model.templateForm.dataEntries.map(item => item.key), ['first', 'keyword1']);
    assert.equal(requests.length, 1);
    assert.equal(requests[0].handler, 'PrivateTemplatesAjax');
    assert.deepEqual(Object.keys(requests[0].payload), ['accountId']);
    assert.equal(requests[0].payload.accountId, 7);
    model.accountId = 8;
    await model.changeAccount();
    assert.equal(model.templateForm.openId, '');
    assert.equal(model.templateForm.templateId, '');
    assert.equal(model.privateTemplates.length, 0);
});

test('template send refuses empty placeholder values', async () => {
    const { model, requests, errors } = workbench('Operations/Index', () => ({}));
    model.templateForm.openId = 'recipient';
    model.templateForm.templateId = 'T1';
    model.templateForm.dataEntries = [{ key: 'first', value: '' }, { key: 'keyword1', value: 'now' }];
    await model.sendTemplate();
    assert.equal(requests.length, 0);
    assert.deepEqual(errors, ['Operations.TemplateFieldRequired']);
});

test('WeCom browsing departments does not query members until explicitly requested', async () => {
    const queries = [];
    const { model } = workbench('WorkWeixin/Inventory', query => {
        queries.push(query);
        return query.get('handler') === 'DepartmentsAjax' ? [{ id: '12', name: 'Sales' }] : { members: [] };
    });
    await model.loadDepartments();
    assert.equal(model.departments[0].name, 'Sales');
    assert.equal(queries[0].get('accountId'), '7');
    await model.loadMembers();
    assert.equal(queries.length, 1);
    model.departmentId = 12;
    await model.loadMembers();
    assert.equal(queries[1].get('departmentId'), '12');
    assert.equal(queries[1].get('includeChildren'), 'false');
    model.resetDirectory();
    assert.equal(model.departments.length, 0);
    assert.equal(model.membersResult, null);
});

test('workbench lookups ignore late results and suppress provider error details', async () => {
    const { model } = workbench('WorkWeixin/Inventory', () => [{ id: '9', name: 'Old account' }]);
    const pending = model.loadDepartments();
    model.accountId = 9;
    await pending;
    assert.equal(model.departments.length, 0);
    const mp = workbench('Operations/Index', () => { throw new Error('sensitive-url'); });
    await mp.model.loadPrivateTemplates();
    assert.deepEqual(mp.errors, ['Operations.LoadFailed']);
});

test('capability drill-down resets stale filters and preserves the module context', async () => {
    let query;
    const { model } = workbench('Capabilities', params => {
        query = params;
        return { items: [{ apiClass: 'BasePayApis' }], total: 1 };
    });
    model.keyword = 'Meeting';
    model.risk = 'Low';
    await model.drillDown('Payment', 'Partial');
    assert.equal(query.get('uid'), 'a&b');
    assert.equal(query.get('platform'), 'Payment');
    assert.equal(query.get('status'), 'Partial');
    assert.equal(query.get('pageIndex'), '1');
    assert.equal(query.get('risk'), '');
    assert.equal(query.get('keyword'), '');
    assert.equal(model.items[0].apiClass, 'BasePayApis');
});

test('release rejects ambiguous audit IDs and changes during confirmation', async () => {
    for (const auditid of [true, Number.MAX_SAFE_INTEGER + 1, ' ', '9007199254740993']) {
        const { model, requests } = workbench('MiniProgram/Releases', () => ({ auditid, status: 0 }));
        await model.auditStatus();
        assert.equal(model.approved, auditid === '9007199254740993');
        model.$confirm = async () => { model.accountId++; };
        await model.confirmRelease(false);
        assert.equal(requests.length, 1);
    }
});

test('a review uses the chosen provider category IDs and cannot carry approval to another app', async () => {
    const { model, requests, errors } = workbench('MiniProgram/Releases', handler => ({
        TemplatesAjax: { template_list: [{ template_id: 17, user_version: '2.1', user_desc: 'rev' }] },
        ReviewOptionsAjax: { pages: ['pages/home'], categories: [{ first_id: 24, second_id: 48, first_class: 'A', second_class: 'B' }] },
        AuditStatusAjax: { auditid: 'audit-88', status: 0 }
    })[handler]);
    await model.loadTemplates();
    model.selectTemplate(17);
    assert.equal(model.userVersion, '2.1');
    await model.loadReviewOptions();
    model.pageAddress = model.pages[0];
    model.pageTitle = 'Home';
    model.categoryIndex = 0;
    await model.submitAudit();
    assert.equal(requests[2].payload.secondId, 48);
    assert.equal(requests[2].payload.pageAddress, 'pages/home');
    assert.equal(model.approved, false);
    await model.auditStatus();
    assert.equal(model.approved, true);
    model.resetApplication();
    assert.equal(model.approved, false);
    assert.equal(model.pages.length, 0);
    assert.deepEqual(errors, []);
});

test('gray and full releases carry the confirmed review ID and require a fresh check before reuse', async () => {
    for (const gray of [true, false]) {
        const { model, requests } = workbench('MiniProgram/Releases', () => ({ auditid: '42', status: 0 }));
        await model.auditStatus();
        await model.confirmRelease(gray);
        await model.confirmRelease(gray);
        assert.equal(requests.length, 2);
        assert.equal(requests[1].handler, gray ? 'GrayStartAjax' : 'ReleaseAjax');
        assert.equal(requests[1].payload.auditId, '42');
    }
});

test('browsing a department never selects the entire department for messaging', async () => {
    const { model, requests, errors } = workbench('WorkWeixin/Messaging', () => ({ id: 'receipt' }));
    model.departmentId = '89';
    model.content = 'Hello';
    assert.equal(model.canSend, false);
    model.selected.members = ['@all'];
    assert.equal(model.canSend, false);
    model.selected.members = ['alice', 'bob'];
    model.selected.tags = ['5'];
    await model.send();
    assert.equal(requests[0].payload.toParty, '');
    assert.equal(requests[0].payload.toUser, 'alice|bob');
    assert.equal(requests[0].payload.toTag, '5');
    assert.deepEqual(errors, []);
});

test('installed subscription fields are built from the account template and cleared only after acceptance', async () => {
    const { model, requests, errors } = workbench('MiniProgram/Subscriptions', handler => handler === 'TemplatesAjax'
        ? { items: [{ priTmplId: 'installed', title: 'Delivery', content: 'Item:{{thing1.DATA}}\nTime：{{time2.DATA}}' }] }
        : {});
    await model.loadTemplates();
    model.chooseTemplate('installed');
    model.openId = 'recipient';
    assert.equal(model.canSend, false);
    assert.equal(model.fields[0].label, 'Item');
    model.fields[0].value = 'book';
    model.fields[1].value = '15:00';
    model.$confirm = async () => { throw 'cancel'; };
    await model.send();
    assert.equal(requests.length, 1);
    assert.equal(model.canSend, true);
    model.$confirm = async () => true;
    await model.send();
    assert.equal(requests[1].handler, 'SendAjax');
    assert.deepEqual(JSON.parse(requests[1].payload.data), { thing1: { value: 'book' }, time2: { value: '15:00' } });
    assert.equal(model.canSend, false);
    assert.equal(model.openId, '');
    assert.deepEqual(errors, []);
});

test('installing a subscription template preserves keyword order and selects the returned private ID', async () => {
    const { model, requests, errors } = workbench('MiniProgram/Subscriptions', handler => ({
        KeywordsAjax: { items: [{ kid: 1, name: 'Time' }, { kid: 5, name: 'Name' }] },
        InstallAjax: { id: 'private' },
        TemplatesAjax: { items: [{ priTmplId: 'private', content: 'Name:{{name1.DATA}}' }] }
    })[handler]);
    model.library = [{ tid: '42', title: 'Test' }];
    model.tid = '42';
    await model.loadKeywords();
    model.selected = [5, 1];
    await model.install();
    assert.deepEqual(requests[1].payload.keywords, [5, 1]);
    assert.equal(model.templateId, 'private');
    assert.equal(model.fields[0].key, 'name1');
    assert.deepEqual(errors, []);
});

test('history rechecks a refund or a closed order without replaying financial actions', async () => {
    const { model, requests, errors } = workbench('Payment/ApiV3', () => ({ items: [], totalCount: 0 }));
    model.transactionId = 'previous';
    await model.recheck({ outRefundNo: 'R1', outTradeNo: 'M1', operation: 'RequestRefund' });
    await model.recheck({ outTradeNo: 'M2', operation: 'CloseOrder' });
    assert.deepEqual(requests.map(item => item.handler), ['QueryRefundAjax', 'QueryOrderAjax']);
    assert.equal(requests[0].payload.outRefundNo, 'R1');
    assert.equal(requests[1].payload.transactionId, '');
    assert.equal(requests[1].payload.outTradeNo, 'M2');
    assert.deepEqual(errors, []);
});

test('preparing a refund never submits or reuses the previous refund number', () => {
    const { model, requests } = workbench('Payment/ApiV3');
    model.orderResult = { transactionId: 'WX-1', outTradeNo: 'M-1', totalFee: 885 };
    model.refundOutRefundNo = 'OLD';
    model.prepareRefund();
    assert.equal(model.refundTransactionId, 'WX-1');
    assert.equal(model.refundOutTradeNo, '');
    assert.equal(model.refundOutRefundNo, '');
    assert.equal(model.refundFee, 885);
    assert.equal(requests.length, 0);
});

test('tag actions post repeated user IDs and the selected MP account as form fields', async () => {
    const { model, requests } = workbench('WeixinUser/Index', () => ({}));
    await model.postTag('BatchTagAjax', { tagId: 11, userIds: [31, 42], remove: false });
    assert.equal(requests[0].payload.get('mpId'), '7');
    assert.deepEqual(requests[0].payload.getAll('userIds'), ['31', '42']);
    assert.equal(requests[0].payload.get('remove'), 'false');
});

test('late inbox responses cannot replace the new profile or discard an unsaved note', async () => {
    let finishFirst;
    const { model } = workbench('WeixinUser/Index', query => query.get('userId') === '1'
        ? new Promise(resolve => { finishFirst = resolve; })
        : { profile: { id: 2, adminRemark: '' }, items: [query.get('channel')], totalCount: 1 });
    const first = model.openProfile({ id: 1, mpAccountId: 11 });
    await model.openProfile({ id: 2, mpAccountId: 22 });
    model.profile.adminRemark = 'pending';
    model.channel = 'support';
    await model.loadHistory(1);
    finishFirst({ profile: { id: 1 }, items: ['old'], totalCount: 1 });
    await first;
    assert.equal(model.profile.id, 2);
    assert.equal(model.profile.adminRemark, 'pending');
    assert.equal(model.historyItems[0], 'support');
});

test('internal notes stay local and target the profile account, even from the global list', async () => {
    const { model, requests, errors } = workbench('WeixinUser/Index', () => ({ adminRemark: 'reviewed' }));
    model.selectedMpAccountId = 0;
    model.profile = { id: 14, mpAccountId: 29, adminRemark: 'reviewed', remark: 'public' };
    model.fetchData = async () => {};
    await model.saveRemark(false);
    assert.equal(requests[0].payload.get('mpId'), '29');
    assert.equal(requests[0].payload.get('remote'), 'false');
    assert.equal(requests[0].payload.get('remark'), 'reviewed');
    assert.equal(model.profile.remark, 'public');
    assert.deepEqual(errors, []);
});

test('after binding a tester, reload the selected app list without resending the WeChat ID', async () => {
    const { model, requests, errors } = workbench('MiniProgram/Testers', () => ({ members: [{ userstr: 'test' }] }));
    model.wechatId = 'test-user';
    await model.bind();
    assert.equal(requests[1].handler, 'ListAjax');
    assert.equal(requests[1].payload.wechatId, '');
    assert.equal(model.members[0].userstr, 'test');
    assert.deepEqual(errors, []);
});
