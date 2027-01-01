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
