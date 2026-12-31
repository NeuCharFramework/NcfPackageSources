'use strict';

const assert = require('assert');
const fs = require('fs');
const path = require('path');
const vm = require('vm');

const indexScriptPath = path.resolve(
    __dirname,
    '../../../Senparc.Areas.Admin/wwwroot/js/Admin/Pages/Index/Index.js');
const detailScriptPath = path.resolve(
    __dirname,
    '../../../Senparc.Areas.Admin/wwwroot/js/Admin/Pages/SenparcTrace/detail.js');

function createIndexContext() {
    let capturedOptions = null;
    const openedUrls = [];
    const clickHandlers = {};
    const charts = {
        firstChart: { id: 'firstChart' },
        secondChart: { id: 'secondChart' }
    };

    const context = vm.createContext({
        window: {
            setInterval() { return 1; },
            clearInterval() { },
            addEventListener() { },
            removeEventListener() { },
            ncfOpenAdminPage(url) {
                openedUrls.push(url);
                return true;
            }
        },
        document: {
            hidden: false,
            documentElement: { getAttribute() { return null; } },
            getElementById(id) { return charts[id] || null; },
            querySelector() { return null; },
            querySelectorAll() { return []; }
        },
        Vue: function Vue(options) {
            capturedOptions = options;
            return options;
        },
        axios: {},
        service: {
            async get() {
                return { data: { data: [] } };
            }
        },
        echarts: {
            getInstanceByDom() { return null; },
            init(element) {
                return {
                    setOption() { },
                    on(eventName, handler) {
                        clickHandlers[element.id + ':' + eventName] = handler;
                    },
                    dispose() { }
                };
            }
        },
        ncfT(key) { return key; },
        console: { log() { }, warn() { }, error() { }, debug() { } },
        Date,
        Math,
        Number,
        Object,
        Array,
        Error,
        Promise,
        String,
        encodeURIComponent,
        setTimeout() { }
    });

    vm.runInContext(fs.readFileSync(indexScriptPath, 'utf8'), context, { filename: indexScriptPath });
    assert.ok(capturedOptions, 'Vue page options should be captured.');

    const viewModel = Object.assign({}, capturedOptions.data());
    Object.keys(capturedOptions.methods).forEach(name => {
        viewModel[name] = capturedOptions.methods[name].bind(viewModel);
    });

    return { viewModel, openedUrls, clickHandlers };
}

function createDetailContext(query) {
    let capturedOptions = null;
    const requests = [];

    const context = vm.createContext({
        window: {},
        Vue: function Vue(options) {
            capturedOptions = options;
            return options;
        },
        service: {
            get(url, config) {
                requests.push({ url, params: config && config.params });
                return Promise.resolve({
                    data: {
                        data: {
                            items: [],
                            total: 0,
                            exceptionCount: 0,
                            fileSize: 0,
                            threads: []
                        }
                    }
                });
            }
        },
        ncfT(key) { return key; },
        resizeUrl() { return query; },
        console: { log() { }, warn() { }, error() { }, debug() { } },
        Date,
        Math,
        Number,
        Object,
        Array,
        Error,
        Promise,
        String,
        clearTimeout() { },
        setTimeout() { }
    });

    vm.runInContext(fs.readFileSync(detailScriptPath, 'utf8'), context, { filename: detailScriptPath });
    assert.ok(capturedOptions, 'DateLog Vue options should be captured.');

    const viewModel = Object.assign({}, capturedOptions.data);
    Object.keys(capturedOptions.methods).forEach(name => {
        viewModel[name] = capturedOptions.methods[name].bind(viewModel);
    });
    viewModel.$message = { error() { }, success() { } };

    return { viewModel, capturedOptions, requests };
}

async function run() {
    const index = createIndexContext();
    index.viewModel.todayDate = '20261231';
    index.viewModel.todayLogData = [
        { senparcTraceType: 'Exception', count: 3 },
        { senparcTraceType: 'Normal', count: 12 }
    ];
    index.viewModel.chartData = [];
    index.viewModel.initChart();

    const pieClick = index.clickHandlers['secondChart:click'];
    assert.ok(pieClick, 'Today log pie chart should register a click handler.');

    pieClick({ componentType: 'series', name: 'Exception' });
    assert.strictEqual(
        index.openedUrls[0],
        '/Admin/SenparcTrace/DateLog?date=20261231&traceType=Exception',
        'Clicking a pie slice should open DateLog filtered by that trace type.');

    pieClick({ componentType: 'series', name: 'Normal', data: { name: 'Normal' } });
    assert.strictEqual(
        index.openedUrls[1],
        '/Admin/SenparcTrace/DateLog?date=20261231&traceType=Normal');

    pieClick({ componentType: 'legend', name: 'Exception' });
    assert.strictEqual(index.openedUrls.length, 2, 'Legend clicks should not open the log page.');

    const exceptionPage = createDetailContext({ date: '20261231', traceType: 'Exception' });
    exceptionPage.capturedOptions.created.call(exceptionPage.viewModel);
    assert.strictEqual(exceptionPage.viewModel.dateTitle, '20261231');
    assert.strictEqual(
        exceptionPage.viewModel.filterConditions.traceType,
        8,
        'DateLog should preselect Exception from the query string.');
    await Promise.resolve();
    assert.strictEqual(exceptionPage.requests[0].params.traceType, 8);
    assert.strictEqual(exceptionPage.requests[0].params.date, '20261231');

    const numericPage = createDetailContext({ date: '20261231', traceType: '2' });
    numericPage.capturedOptions.created.call(numericPage.viewModel);
    assert.strictEqual(numericPage.viewModel.filterConditions.traceType, 2);

    const unfilteredPage = createDetailContext({ date: '20261231' });
    unfilteredPage.capturedOptions.created.call(unfilteredPage.viewModel);
    assert.strictEqual(unfilteredPage.viewModel.filterConditions.traceType, '');
}

run().then(() => {
    console.log('Today log pie filter tests passed.');
}).catch(error => {
    console.error(error);
    process.exitCode = 1;
});
