const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

const source = fs.readFileSync(path.join(__dirname,
  '../../Senparc.Xncf.NeuCharChat/wwwroot/js/Admin/Pages/NeuCharChat/Chat.js'), 'utf8');

function getMethods() {
  let options;
  const context = {
    window: { ChatLauncherMixin: {} },
    Vue: function (value) { options = value; },
    console
  };
  vm.runInNewContext(source, context);
  return options.methods;
}

test('only exposes persisted assistant text events as completed live outputs', () => {
  const methods = getMethods();
  const outputs = methods.getFinalizedLiveAssistantOutputs.call({
    liveTrajectoryEvents: [
      { id: 0, sequence: 4, eventType: 'assistant.text', content: 'Still generating' },
      { id: 12, sequence: 8, eventType: 'tool.result', content: 'Tool output' },
      { id: 11, sequence: 3, eventType: 'assistant.text', content: 'First confirmed' },
      { id: 13, sequence: 9, eventType: 'assistant.text', content: 'Second confirmed' }
    ]
  });

  assert.deepEqual(Array.from(outputs, event => [event.sequence, event.content]), [
    [3, 'First confirmed'],
    [9, 'Second confirmed']
  ]);
});

test('a live preview cannot replace a persisted trajectory event during reconnect', () => {
  const methods = getMethods();
  const persisted = {
    id: 11, sequence: 3, eventType: 'assistant.text',
    content: 'Confirmed', correlationId: 'phase-1'
  };
  const run = { liveTrajectoryEvents: [persisted] };
  const chat = { sessionRuns: { 7: run }, runningSessionId: 7 };

  methods.upsertLiveTrajectoryEvent.call(chat, {
    id: 0, sequence: 3, eventType: 'assistant.text',
    content: 'Unconfirmed duplicate', correlationId: 'phase-1'
  }, 7);

  assert.equal(run.liveTrajectoryEvents[0], persisted);
});

test('completed trajectory output moves out of the draft while thinking remains visible', () => {
  const methods = getMethods();
  const run = {
    liveAssistantText: 'Completed answer',
    liveThinkingText: 'Checking the next step',
    liveTrajectoryEvents: []
  };
  const chat = Object.assign({}, methods, {
    currentSessionId: 7,
    runningSessionId: 7,
    sessionRuns: { 7: run },
    updateActiveTask() {},
    scrollLivePreviewToBottom() {}
  });

  methods.handleLiveStreamEvent.call(chat, 'trajectory-event', {
    trajectoryId: 21,
    trajectoryEvent: {
      id: 32,
      sequence: 5,
      eventType: 'assistant.text',
      content: 'Completed answer'
    }
  }, 0, 7);

  assert.equal(run.liveAssistantText, '');
  assert.equal(run.liveThinkingText, 'Checking the next step');
  assert.equal(methods.getFinalizedLiveAssistantOutputs.call(run).length, 1);
});
