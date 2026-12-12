const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

const root = path.join(__dirname, '../../Senparc.Xncf.NeuCharChat');
const source = fs.readFileSync(path.join(root, 'wwwroot/js/Admin/Pages/NeuCharChat/Chat.js'), 'utf8');

test('Harness retains output limits above the previous 8000-token cap', () => {
  let options;
  vm.runInNewContext(source, {
    window: { ChatLauncherMixin: {} },
    Vue: function (value) { options = value; },
    console
  });
  const state = {
    harnessMaxIterations: 32,
    harnessCapabilities: {},
    chatMaxOutputTokens: 10000
  };
  assert.equal(options.methods.buildHarnessOptions.call(state).maxOutputTokens, 10000);
  state.chatMaxOutputTokens = 32000;
  assert.equal(options.methods.buildHarnessOptions.call(state).maxOutputTokens, 32000);
});
