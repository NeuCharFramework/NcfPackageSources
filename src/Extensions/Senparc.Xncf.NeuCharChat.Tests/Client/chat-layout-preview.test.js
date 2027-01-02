const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

const moduleRoot = path.join(__dirname, '../../Senparc.Xncf.NeuCharChat');
const source = fs.readFileSync(path.join(moduleRoot,
  'wwwroot/js/Admin/Pages/NeuCharChat/Chat.js'), 'utf8');

function getMethods() {
  let options;
  const context = {
    window: { ChatLauncherMixin: {}, innerHeight: 900 },
    Vue: function (value) { options = value; },
    DOMPurify: { sanitize(value) { return value; } },
    ncfT(key) { return key; },
    console
  };
  vm.runInNewContext(source, context);
  return options.methods;
}

test('message HTML previews expand to their natural height up to 67vh', () => {
  const methods = getMethods();
  const chat = {
    richPreviewResizeObserver: { observe() {} },
    resizeRichPreviewFrame: methods.resizeRichPreviewFrame
  };
  const frame = {
    style: {},
    contentDocument: {
      body: { scrollHeight: 420 },
      documentElement: { scrollHeight: 432 }
    }
  };

  methods.resizeRichPreviewFrame.call(chat, frame);
  assert.equal(frame.style.height, '432px');

  frame.contentDocument.body.scrollHeight = 900;
  frame.contentDocument.documentElement.scrollHeight = 910;
  methods.resizeRichPreviewFrame.call(chat, frame);
  assert.equal(frame.style.height, '603px');
});

test('generated HTML previews stay script-disabled while allowing parent height measurement', () => {
  const methods = getMethods();
  const preview = methods.buildMessageRichPreview.call({
    escapeHtmlAttribute(value) {
      return String(value).replace(/"/g, '&quot;');
    },
    escapeHtmlText(value) {
      return String(value).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
    }
  }, 'html', '<main>Preview</main>');

  assert.match(preview, /sandbox="allow-same-origin"/);
  assert.doesNotMatch(preview, /sandbox="[^"]*allow-scripts/);
});

test('chat bubbles and rich previews use the widened responsive layout and 67vh cap', () => {
  const styles = fs.readFileSync(path.join(moduleRoot,
    'wwwroot/css/Admin/Pages/NeuCharChat/Chat.css'), 'utf8');

  assert.match(styles, /\.admin-chat-container \.message-user\s*\{\s*justify-content:\s*flex-end;/);
  assert.match(styles, /\.admin-chat-container \.message-item\s*\{\s*width:\s*min\(100%,\s*1600px\);\s*margin-inline:\s*auto;/);
  assert.match(styles, /\.admin-chat-container \.message-content\s*\{[^}]*max-width:\s*min\(1280px,\s*calc\(100% - clamp\(32px,\s*9vw,\s*160px\)\)\)/s);
  assert.match(styles, /\.admin-chat-container \.message-user \.message-content\s*\{\s*margin-left:\s*auto;/);
  assert.match(styles, /\.admin-chat-container \.message-user \.message-text\s*\{\s*padding-left:\s*22px;/);
  assert.match(styles, /\.admin-chat-container \.messages-container\s*\{\s*padding:\s*26px clamp\(18px,\s*4vw,\s*96px\);/);
  assert.match(styles, /\.admin-chat-container \.chat-rich-preview-frame\s*\{[^}]*max-height:\s*67vh/s);
  assert.match(styles, /\.admin-chat-container \.chat-rich-preview-source\s*\{[^}]*max-height:\s*67vh/s);
});
