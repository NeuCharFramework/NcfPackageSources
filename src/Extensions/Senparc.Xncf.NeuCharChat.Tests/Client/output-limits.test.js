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

test('network recovery attaches only to the same run without resending the request', async () => {
    let options;
    const statuses = [
      { running: true, requestId: 'old-run' },
      { running: true, requestId: 'new-run' }
    ];
    vm.runInNewContext(source, {
      window: { ChatLauncherMixin: {} },
      Vue: function (value) { options = value; },
      console, setTimeout: fn => fn(),
      fetch: async () => ({ ok: true, json: async () => statuses.shift() })
    });
    const calls = [];
    const state = {
      async consumeNeuCharChatStream(data, id, signal, url) {
        calls.push(url || 'POST');
        if (!url) throw new TypeError('connection lost');
        return true;
      }
    };
    await options.methods.consumeNeuCharChatStreamWithRecovery.call(state,
      { sessionId: 7, clientRunId: 'new-run' }, null, null);
    assert.equal(calls.length, 2);
    assert.equal(calls[0], 'POST');
    assert.match(calls[1], /attach\?sessionId=7&requestId=new-run/);
});

test('network recovery reports an unknown outcome instead of trusting an older run', async () => {
    let options;
    vm.runInNewContext(source, {
      window: { ChatLauncherMixin: {} },
      Vue: function (value) { options = value; },
      console, setTimeout: fn => fn(), ncfT: key => key,
      fetch: async () => ({ ok: true, json: async () => ({
        justFinished: true, terminalEvent: 'done', requestId: 'old-run'
      }) })
    });
    let sends = 0;
    const state = { async consumeNeuCharChatStream() { sends++; throw new TypeError('offline'); } };
    await assert.rejects(options.methods.consumeNeuCharChatStreamWithRecovery.call(state,
      { sessionId: 7, clientRunId: 'new-run' }, null, null),
    { name: 'NeuCharChatOutcomeUnknown' });
    assert.equal(sends, 1);
});

test('network recovery reports a terminal server failure rather than success', async () => {
      let options;
      vm.runInNewContext(source, {
        window: { ChatLauncherMixin: {} },
        Vue: function (value) { options = value; },
        console: { warn() {} }, setTimeout: fn => fn(),
        fetch: async () => ({ ok: true, json: async () => ({
          justFinished: true, requestId: 'run', terminalEvent: 'error',
          terminalPayload: '{"message":"provider failed"}'
        }) })
      });
      const state = {
        async consumeNeuCharChatStream() { throw new TypeError('offline'); },
        handleLiveStreamEvent: options.methods.handleLiveStreamEvent,
        sessionRuns: { 7: { messages: [] } }, currentSessionId: 7,
        finishActiveTask() {}
      };
      await assert.rejects(options.methods.consumeNeuCharChatStreamWithRecovery.call(state,
        { sessionId: 7, clientRunId: 'run' }, null, null),
      { name: 'NeuCharChatTerminalError', message: 'provider failed' });
});

test('chat handoff preserves draft, settings, and uploaded attachments', async () => {
        let options;
        vm.runInNewContext(source, {
          window: { ChatLauncherMixin: {} },
          Vue: function (value) { options = value; }, console,
          ncfT: key => key
        });
        const methods = options.methods;
        const state = {
          currentSessionId: 7, inputMessage: 'a long draft', chatMode: 'execute',
          chatMaxOutputTokens: 32000, harnessMaxIterations: 48,
          selectedModuleUids: ['module-1'],
          pendingAttachments: [{ relativePath: 'file.txt', eTag: 'etag', localPreviewUrl: 'blob:local' }],
          chatModeValue: () => 2, capturePromptReferences: () => [{ id: 1 }]
        };
        const handoff = methods.exportChatHandoff.call(state);
        assert.equal(handoff.inputMessage, 'a long draft');
        assert.equal(handoff.pendingAttachments[0].localPreviewUrl, undefined);
        const restored = {
          currentSessionId: 7, $nextTick: async () => {},
          restorePromptReferences: async (target, refs) => { restored.refs = refs; }
        };
        await methods.restoreChatHandoff.call(restored, handoff);
        assert.equal(restored.inputMessage, state.inputMessage);
        assert.equal(restored.chatMaxOutputTokens, 32000);
        assert.equal(restored.harnessMaxIterations, 48);
        assert.equal(restored.pendingAttachments[0].eTag, 'etag');
        assert.equal(restored.refs[0].id, 1);
        await assert.rejects(methods.restoreChatHandoff.call({ currentSessionId: 8 }, handoff));
});
