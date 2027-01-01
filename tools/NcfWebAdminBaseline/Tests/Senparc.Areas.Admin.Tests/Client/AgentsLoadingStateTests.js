'use strict';

const assert = require('assert');
const fs = require('fs');
const path = require('path');
const vm = require('vm');

const root = path.resolve(__dirname, '../../../../../');
const scriptDir = path.join(root, 'src/Extensions/Senparc.Xncf.AgentsManager/wwwroot/js/AgentsManager');
const pagePath = path.join(root, 'src/Extensions/Senparc.Xncf.AgentsManager/Areas/Admin/Pages/AgentsManager/Index.cshtml');
const scriptFiles = [
    'studio-state.js',
    'agents-app-utils.js',
    'agents-app-data.js',
    'agents-app-computed.js',
    'agents-app-methods-core.js',
    'agents-app-methods-remote-agent.js',
    'agents-app-methods-agent-group.js',
    'agents-app-methods-task.js',
    'agents-app-methods-groupstart-editor.js',
    'agents-app-methods-manage.js',
    'agents-app-methods-plugin-mcp.js',
    'agents-app-components.js',
    'studio.js',
    'index.js',
];
const script = scriptFiles.map(name => fs.readFileSync(path.join(scriptDir, name), 'utf8')).join('\n;\n');
const page = fs.readFileSync(pagePath, 'utf8');

let capturedOptions = null;
let nextGet = null;
let nextPost = null;
let hashChangeHandler = null;
const success = data => ({ data: { success: true, data } });

function Vue(options) {
    capturedOptions = options;
    return options;
}
Vue.component = () => { };
Vue.directive = () => { };

const serviceAM = {
    get() {
        if (nextGet) {
            const pending = nextGet;
            nextGet = null;
            return pending.promise;
        }
        return Promise.resolve(success({ list: [], chatTaskList: [] }));
    },
    post() {
        if (nextPost) {
            const pending = nextPost;
            nextPost = null;
            return pending.promise;
        }
        return Promise.resolve(success([]));
    }
};

const context = vm.createContext({
    Vue,
    serviceAM,
    ncfST: key => key,
    console: { log() { }, warn() { }, error() { } },
    app: { $message() { } },
    document: {},
    setTimeout,
    clearTimeout,
    setImmediate,
    Date,
    Math,
    Number,
    Object,
    Array,
    Error,
    Promise,
    String,
    Map,
    Set,
    URL,
    URLSearchParams,
    formatDate(value) { return value; }
});
context.location = {
    _hash: '',
    get hash() { return this._hash; },
    set hash(value) {
        this._hash = value;
        if (hashChangeHandler) setImmediate(hashChangeHandler);
    }
};
context.addEventListener = (eventName, handler) => {
    if (eventName === 'hashchange') hashChangeHandler = handler;
};
context.window = context;

function deferred() {
    let resolve;
    const promise = new Promise(done => { resolve = done; });
    return { promise, resolve };
}

function createViewModel() {
    const viewModel = Object.assign({
        $refs: {},
        $options: { data: capturedOptions.data },
        $set(target, key, value) { target[key] = value; },
        $delete(target, key) { delete target[key]; },
        $nextTick(callback) { callback(); },
        calcAgentFillNum() { },
        refreshAgentGraphSnapshot() { }
    }, capturedOptions.data());
    Object.keys(capturedOptions.methods).forEach(name => {
        viewModel[name] = capturedOptions.methods[name].bind(viewModel);
    });
    return viewModel;
}

async function run() {
    vm.runInContext(script, context, { filename: path.join(scriptDir, 'index.js') });
    assert.ok(capturedOptions, 'AgentsManager Vue options should be captured.');

    const viewModel = createViewModel();
    hashChangeHandler = () => viewModel.applyHashRoute();
    assert.strictEqual(viewModel.listLoaded.agent, false);
    assert.strictEqual(viewModel.listLoaded.group, false);
    assert.strictEqual(viewModel.listLoaded.task, false);

    let pending = deferred();
    nextGet = pending;
    const agentLoad = viewModel.getAgentListData('agent');
    assert.strictEqual(viewModel.listLoading.agent, true, 'Agent list should show loading while its request is pending.');
    pending.resolve(success({ list: [] }));
    await agentLoad;
    assert.strictEqual(viewModel.listLoading.agent, false);
    assert.strictEqual(viewModel.listLoaded.agent, true, 'An empty agent response should enable the empty state.');

    pending = deferred();
    nextGet = pending;
    const groupLoad = viewModel.getGroupListData('group');
    assert.strictEqual(viewModel.listLoading.group, true, 'Group list should show loading before its request completes.');
    pending.resolve(success({ list: [] }));
    await groupLoad;
    assert.strictEqual(viewModel.listLoading.group, false);
    assert.strictEqual(viewModel.listLoaded.group, true);

    pending = deferred();
    nextPost = pending;
    const taskLoad = viewModel.gettaskListData('task');
    assert.strictEqual(viewModel.listLoading.task, true, 'Task list should show loading before its request completes.');
    pending.resolve(success([]));
    await taskLoad;
    assert.strictEqual(viewModel.listLoading.task, false);
    assert.strictEqual(viewModel.listLoaded.task, true);

    let routeApplications = 0;
    viewModel.applyHashRoute = () => { routeApplications += 1; };
    viewModel.navigateByHash({ tab: 'first', agentId: 7 });
    assert.strictEqual(routeApplications, 0, 'A changed hash should be applied by its hashchange event, not twice.');
    await new Promise(resolve => setImmediate(resolve));
    assert.strictEqual(routeApplications, 1, 'A navigation should apply its route once.');

    viewModel.applyHashRoute = capturedOptions.methods.applyHashRoute.bind(viewModel);
    viewModel.agentList = [{ id: 7, name: 'Loaded agent' }];
    viewModel.listLoaded.agent = true;
    viewModel.tabsActiveName = 'first';
    viewModel.agentListViewMode = 'panel';
    context.location._hash = '#tab=first&agentId=7';
    let unnecessaryListRequests = 0;
    let detailLoads = 0;
    viewModel.getAgentListData = async () => { unnecessaryListRequests += 1; };
    viewModel.getAgentDetailData = () => {
        detailLoads += 1;
        viewModel.detailsLoading.agent = true;
    };
    viewModel.getGroupListData = () => { };
    viewModel.clearHistoryTimer = () => { };
    viewModel.stopAgentGraphPolling = () => { };
    viewModel.resetAgentDetailsQuery = () => { };
    viewModel.handleAgentListViewModeChange = () => { };
    viewModel.syncHashRoute = () => { };
    await viewModel.applyHashRoute();
    assert.strictEqual(unnecessaryListRequests, 0, 'Selecting an already loaded agent should not reload the left list.');
    assert.strictEqual(detailLoads, 1, 'Selecting an agent should start loading its right-side details immediately.');
    assert.strictEqual(viewModel.listLoading.agent, false, 'The left list must not show a loading mask during detail selection.');
    assert.strictEqual(viewModel.detailsLoading.agent, true, 'The right detail panel should show its loading mask.');

    assert.match(page, /v-else-if="listLoaded\.agent"/);
    assert.match(page, /listLoaded\.agent && agentList\.length === 0/);
    assert.match(page, /v-else-if="listLoaded\.group"/);
    assert.match(page, /v-else-if="listLoaded\.task"/);
    assert.match(page, /v-else-if="detailsLoaded\.agent"/);
    assert.match(page, /v-else-if="detailsLoaded\.task"/);

    console.log('AgentsLoadingStateTests passed');
}

run().catch(error => {
    console.error(error);
    process.exitCode = 1;
});
