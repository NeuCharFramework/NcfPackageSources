'use strict';

const assert = require('assert');
const fs = require('fs');
const path = require('path');
const vm = require('vm');

const replayScriptPath = path.resolve(__dirname,
    '../../../../../src/Extensions/Senparc.Xncf.NeuCharWorkflow/wwwroot/js/NeuCharWorkflow/Replay.js');
let replayVueOptions = null;
function Vue(options) {
    replayVueOptions = options;
}

const sandbox = {
    Vue,
    window: {},
    service: {},
    NeuCharWorkflowUi: {
        unwrap(value) { return value; },
        parseJson(value, fallback) {
            try { return value ? JSON.parse(value) : fallback; } catch { return fallback; }
        }
    },
    ncfWorkflowText(value) { return value; },
    ncfST(value) { return value; },
    console
};
vm.createContext(sandbox);
vm.runInContext(fs.readFileSync(replayScriptPath, 'utf8'), sandbox, { filename: replayScriptPath });

const layoutGraph = graph => {
    const context = {
        graph,
        isHorizontalLayout: replayVueOptions.methods.isHorizontalLayout
    };
    replayVueOptions.methods.ensureGraphLayout.call(context);
    return graph;
};

const stackedVerticalGraph = layoutGraph({
    layout: { direction: 'vertical' },
    nodes: [
        { id: 'trigger', type: 'manual-trigger', x: 0, y: 0 },
        { id: 'function', type: 'function', x: 0, y: 0 },
        { id: 'end', type: 'end', x: 0, y: 0 }
    ],
    edges: [
        { source: 'trigger', target: 'function' },
        { source: 'function', target: 'end' }
    ]
});
assert.deepStrictEqual(stackedVerticalGraph.nodes.map(node => [node.x, node.y]), [
    [40, 40],
    [40, 190],
    [40, 340]
], 'A replay snapshot with stacked nodes should restore a vertical, edge-following layout.');

const stackedHorizontalGraph = layoutGraph({
    layout: { direction: 'horizontal' },
    nodes: [
        { id: 'trigger', type: 'manual-trigger', x: 0, y: 0 },
        { id: 'first', type: 'function', x: 0, y: 0 },
        { id: 'second', type: 'function', x: 0, y: 0 }
    ],
    edges: [
        { source: 'trigger', target: 'first' },
        { source: 'trigger', target: 'second' }
    ]
});
assert.deepStrictEqual(stackedHorizontalGraph.nodes.map(node => [node.x, node.y]), [
    [40, 40],
    [340, 40],
    [340, 150]
], 'A replay snapshot with stacked nodes should preserve its horizontal reading direction.');

const existingLayout = {
    layout: { direction: 'vertical' },
    nodes: [
        { id: 'trigger', type: 'manual-trigger', x: 120, y: 80 },
        { id: 'end', type: 'end', x: 120, y: 240 }
    ],
    edges: [{ source: 'trigger', target: 'end' }]
};
layoutGraph(existingLayout);
assert.deepStrictEqual(existingLayout.nodes.map(node => [node.x, node.y]), [
    [120, 80],
    [120, 240]
], 'Replay should preserve valid saved node positions.');

async function verifyReplayLoadRestoresStackedGraphLayout() {
    sandbox.service.get = async () => ({
        events: [],
        definition: {
            graphJson: JSON.stringify({
                layout: { direction: 'vertical' },
                nodes: [
                    { id: 'trigger', type: 'manual-trigger', x: 0, y: 0 },
                    { id: 'end', type: 'end', x: 0, y: 0 }
                ],
                edges: [{ source: 'trigger', target: 'end' }]
            })
        }
    });

    const context = {
        loading: false,
        timelineChunkSize: 300,
        routeExecutionLogId() { return 1; },
        ensureGraphLayout: replayVueOptions.methods.ensureGraphLayout,
        isHorizontalLayout: replayVueOptions.methods.isHorizontalLayout,
        scheduleInitialCenter() {},
        errorMessage(error) { return error.message; }
    };
    await replayVueOptions.methods.loadReplay.call(context);

    assert.deepStrictEqual(context.graph.nodes.map(node => [node.x, node.y]), [
        [40, 40],
        [40, 190]
    ], 'Loading a replay should apply the fallback layout before rendering its graph.');
}

verifyReplayLoadRestoresStackedGraphLayout().then(() => {
    console.log('Workflow replay layout tests passed.');
}).catch(error => {
    console.error(error);
    process.exitCode = 1;
});
