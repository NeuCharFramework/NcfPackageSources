const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

const source = fs.readFileSync(path.join(__dirname,
  '../../Senparc.Xncf.NeuCharChat/wwwroot/js/Admin/Pages/NeuCharChat/Chat.js'), 'utf8');

function getAssistantOutputSegments(messageList, message) {
  let options;
  const context = {
    window: { ChatLauncherMixin: {} },
    Vue: function (value) { options = value; },
    console
  };
  vm.runInNewContext(source, context);
  return options.methods.getAssistantOutputSegments.call({ messageList }, message);
}

test('splits a combined assistant reply into matching trajectory output phases', () => {
  const previous = { id: 1, roleType: 1, trajectoryId: 7, trajectorySequence: 4 };
  const message = {
    id: 2,
    roleType: 1,
    trajectoryId: 7,
    trajectorySequence: 10,
    content: 'Plan\n\nFinal answer',
    trajectoryEvents: [
      { sequence: 2, eventType: 'assistant.text', content: 'Earlier reply' },
      { sequence: 5, eventType: 'assistant.text', content: 'Plan' },
      { sequence: 6, eventType: 'tool.call', content: 'run tool' },
      { sequence: 8, eventType: 'assistant.text', content: 'Final answer' },
      { sequence: 9, eventType: 'TextReasoningContent', content: 'reasoning' }
    ]
  };

  const segments = getAssistantOutputSegments([previous, message], message);
  assert.deepEqual(Array.from(segments, segment =>
    [segment.sequence, segment.content, segment.index, segment.isFinal]), [
    [5, 'Plan', 1, false],
    [8, 'Final answer', 2, true]
  ]);
});

test('does not split when trajectory output does not exactly match the saved reply', () => {
  const message = {
    id: 3,
    roleType: 1,
    trajectoryId: 9,
    trajectorySequence: 5,
    content: 'An ordinary paragraph\n\nAnother paragraph',
    trajectoryEvents: [
      { sequence: 2, eventType: 'assistant.text', content: 'Partial response' },
      { sequence: 4, eventType: 'assistant.text', content: 'Different response' }
    ]
  };

  assert.equal(getAssistantOutputSegments([message], message).length, 0);
});

test('completed messages show only the final segment until earlier outputs are expanded', () => {
  let options;
  const context = {
    window: { ChatLauncherMixin: {} },
    Vue: function (value) { options = value; },
    console
  };
  vm.runInNewContext(source, context);

  const message = {
    id: 4,
    roleType: 1,
    trajectoryId: 12,
    trajectorySequence: 6,
    content: 'First phase\n\nFinal phase',
    trajectoryEvents: [
      { sequence: 2, eventType: 'assistant.text', content: 'First phase' },
      { sequence: 5, eventType: 'assistant.text', content: 'Final phase' }
    ]
  };
  const app = {
    messageList: [message],
    $set(target, key, value) { target[key] = value; },
    ...options.methods
  };

  assert.deepEqual(Array.from(app.displayedAssistantOutputSegments(message), segment => segment.content), [
    'Final phase'
  ]);
  app.toggleAssistantOutputSegments(message);
  assert.deepEqual(Array.from(app.displayedAssistantOutputSegments(message), segment => segment.content), [
    'First phase',
    'Final phase'
  ]);
  app.toggleAssistantOutputSegments(message);
  assert.deepEqual(Array.from(app.displayedAssistantOutputSegments(message), segment => segment.content), [
    'Final phase'
  ]);
});

test('trajectory output segment numbers ignore non-output events', () => {
  let options;
  const context = {
    window: { ChatLauncherMixin: {} },
    Vue: function (value) { options = value; },
    console
  };
  vm.runInNewContext(source, context);

  const app = {
    selectedTrajectoryEvents: [
      { sequence: 1, eventType: 'request' },
      { sequence: 2, eventType: 'assistant.text' },
      { sequence: 3, eventType: 'tool.call' },
      { sequence: 5, eventType: 'assistant.text' },
      { sequence: 6, eventType: 'TextReasoningContent' },
      { sequence: 8, eventType: 'assistant.text' }
    ],
    ...options.methods
  };

  assert.equal(app.trajectoryOutputSegmentNumber({ sequence: 5 }), 2);
  assert.equal(app.trajectoryOutputSegmentNumber({ sequence: 8 }), 3);
});
