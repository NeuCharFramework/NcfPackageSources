const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');
const { TextDecoder, TextEncoder } = require('node:util');

const script = fs.readFileSync(path.join(__dirname, '..', 'wwwroot', 'js', 'Admin', 'FileManager', 'index.js'), 'utf8');

function createApp(response) {
    let options;
    const context = {
        window: { location: { pathname: '/Admin/FileManager/Index' } },
        Vue: function (value) { options = value; },
        TextDecoder,
        axios: { get: response }
    };
    vm.runInNewContext(script, context);
    return Object.assign(options.data(), options.methods, { $message: { warning() {} } });
}

test('HTML and HTM default to webpage preview with source preserved', async () => {
    const source = '<!doctype html><h1>Hello</h1><script>document.body.dataset.ready = "yes"</script>';
    const app = createApp(async () => ({ data: new TextEncoder().encode(source) }));

    assert.equal(app.getPreviewKind('INDEX.HTML'), 'webpage');
    assert.equal(app.getPreviewKind('index.htm'), 'webpage');
    await app.previewFile({ id: 1, fileName: 'index.html' });
    assert.equal(app.filePreviewDialog.mode, 'webpage');
    assert.equal(app.filePreviewDialog.content, source);
    assert.equal(app.filePreviewDialog.loading, false);
});

test('plain text remains text and failed HTML requests show an error', async () => {
    const app = createApp(async () => ({ data: new TextEncoder().encode('hello') }));
    await app.previewFile({ id: 1, fileName: 'test.txt' });
    assert.equal(app.filePreviewDialog.mode, 'text');
    assert.equal(app.filePreviewDialog.content, 'hello');

    app.fetchPreviewArrayBuffer = async () => { throw new Error('network error'); };
    await app.previewFile({ id: 2, fileName: 'index.htm' });
    assert.equal(app.filePreviewDialog.mode, 'error');
    assert.match(app.filePreviewDialog.error, /network error/);
    assert.equal(app.filePreviewDialog.loading, false);
});

test('page fallback replaces stale HTML-as-text preview methods', async () => {
    const page = fs.readFileSync(path.join(__dirname, '..', 'Areas', 'Admin', 'Pages', 'FileManager', 'Index.cshtml'), 'utf8');
    const start = page.indexOf("                if (typeof vm.previewFile !== 'function'");
    const end = page.indexOf("                if (typeof vm.getList === 'function' && !vm.__fileListPatched)", start);
    assert.ok(start >= 0 && end > start);
    const fallback = page.slice(start, end);
    const source = '<!doctype html><style>body{background:beige}</style><h1>Fresh Foods</h1>';
    const app = {
        getPreviewKind: () => 'text',
        previewFile: () => { throw new Error('Stale preview must be replaced'); }
    };
    vm.runInNewContext(fallback, {
        vm: app,
        window: { location: { pathname: '/Admin/FileManager/Index' } },
        axios: { get: async () => ({ data: new TextEncoder().encode(source) }) },
        TextDecoder,
        ncfST: key => key
    });
    await app.previewFile({ id: 1, fileName: 'index.html' });
    assert.equal(app.filePreviewDialog.mode, 'webpage');
    assert.equal(app.filePreviewDialog.content, source);
    assert.equal(app.filePreviewDialog.loading, false);
    assert.equal(app.getPreviewKind('index.HTM'), 'webpage');

    const updatedPreview = app.previewFile;
    vm.runInNewContext(fallback, { vm: app });
    assert.equal(app.previewFile, updatedPreview);
});
