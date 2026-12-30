const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');

test('Chat pages use loading directives for sidebar and main loading states', function () {
    const page = fs.readFileSync(
        path.resolve(
            __dirname,
            '../../../../../src/Extensions/Senparc.Xncf.NeuCharChat/Areas/Admin/Pages/NeuCharChat/Chat.cshtml'),
        'utf8');

    assert.match(page, /class="session-list" v-loading="loadingSessions"/);
    assert.match(page, /class="messages-container"[^>]*v-loading="loadingMessages"/);
    assert.match(page, /class="chat-workspace-file-list" v-loading="workspaceEntriesLoading"/);

    const theme = fs.readFileSync(
        path.join(admin, 'wwwroot/css/Admin/Shared/AdminTheme.css'),
        'utf8');
    assert.match(theme, /\.el-loading-mask[\s\S]*rgba\(17, 24, 39, \.78\)/);
});
