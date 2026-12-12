const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

const source = fs.readFileSync(path.join(__dirname,
  '../../Senparc.Xncf.NeuCharChat/wwwroot/js/Admin/Pages/NeuCharChat/Chat.js'), 'utf8');

function createChat(responseSessionId = 1) {
  const requests = [];
  let options;
  const context = {
    window: { ChatLauncherMixin: {} },
    Vue: function (value) { options = value; },
    console,
    service: {
      async post(url, payload) {
        requests.push({ url, payload });
        return { data: { success: true, data: { sessionId: responseSessionId, harness: {} } } };
      }
    }
  };
  vm.runInNewContext(source, context);

  const chat = {
    ...options.methods,
    currentSessionId: 1,
    currentSessionAiModelId: '23',
    sessionRuns: {},
    messageList: [],
    normalizeAiModelId(value) {
      const parsed = Number.parseInt(value, 10);
      return Number.isInteger(parsed) && parsed > 0 ? parsed : 0;
    },
    beginSessionRun: () => ({ messages: [] }),
    resetLiveRun() {},
    bindRunLiveView() {},
    clearRecentTasks() {},
    reportMemoryUpdate() {},
    async loadSessionList() {},
    async loadMemoryMode() {},
    async loadTrajectoryList() {},
    async openTrajectory() {},
    async switchSession(id) { this.switchedSession = id; },
    setSessionAiModelId(id, modelId) { this.branchModel = { id, modelId }; },
    markSessionUnread() {},
    releaseSessionRun() { this.isSending = false; },
    $message: {
      success() {},
      error(message) { throw new Error(message); }
    }
  };
  return { chat, requests };
}

test('approval and rejection send the selected model, including the default', async () => {
  const { chat, requests } = createChat();
  const approval = { requestId: 'request', toolCallId: 'call', toolName: 'workflow_create' };

  await chat.respondApproval(7, approval, true);
  chat.currentSessionAiModelId = 0;
  await chat.respondApproval(7, approval, false);

  assert.equal(requests[0].payload.aiModelId, 23);
  assert.equal(requests[0].payload.approved, true);
  assert.equal(requests[1].payload.aiModelId, 0);
  assert.equal(requests[1].payload.approved, false);
});

test('resume and fork use the selected model and the branch retains it', async () => {
  const { chat, requests } = createChat(2);
  await chat.runTrajectoryAction('resume', { trajectoryId: 7, instruction: 'continue' });
  await chat.runTrajectoryAction('fork', { trajectoryId: 7, forkFromSequence: 4 });

  assert.match(requests[0].url, /ResumeTrajectoryAsync$/);
  assert.equal(requests[0].payload.aiModelId, 23);
  assert.match(requests[1].url, /ForkTrajectoryAsync$/);
  assert.equal(requests[1].payload.aiModelId, 23);
  assert.deepEqual(chat.branchModel, { id: 2, modelId: 23 });
  assert.equal(chat.switchedSession, 2);
});
