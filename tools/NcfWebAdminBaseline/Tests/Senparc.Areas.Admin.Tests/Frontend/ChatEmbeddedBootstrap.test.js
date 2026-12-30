const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const repo = path.resolve(__dirname, '../../../../../');

test('embedded Chat layout does not render footer controls without its footer mixin', function () {
    const layout = fs.readFileSync(
        path.join(repo, 'tools/NcfWebAdminBaseline/Senparc.Areas.Admin/Areas/Admin/Pages/Shared/_Layout_Vue.cshtml'),
        'utf8');
    const chat = fs.readFileSync(
        path.join(repo, 'src/Extensions/Senparc.Xncf.NeuCharChat/wwwroot/js/Admin/Pages/NeuCharChat/Chat.js'),
        'utf8');

    assert.match(layout, /@if \(!isEmbedded\)\s*\{\s*<el-footer class="footer"/);
    assert.match(layout, /<\/el-footer>\s*\}\s*<\/el-container>/);
    assert.match(layout, /@if \(!isEmbedded\)\s*\{\s*<el-dialog[\s\S]*?:visible\.sync="footerAiDialogVisible"/);
    assert.match(chat, /const workspaceContainer = this\.\$refs\.workspaceContainer/);
    assert.match(chat, /typeof ResizeObserver === 'function'/);
});
