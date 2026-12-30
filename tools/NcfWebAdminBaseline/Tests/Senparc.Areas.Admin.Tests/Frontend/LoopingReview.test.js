const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const test = require('node:test');

const pagePath = path.resolve(
    __dirname,
    '../../../Senparc.Areas.Admin/Areas/Admin/Pages/Looping/Review.cshtml');

function createReviewer(fetch) {
    const source = fs.readFileSync(pagePath, 'utf8');
    const scriptMatch = source.match(/@section scripts\s*\{\s*<script>([\s\S]*?)<\/script>/);
    assert.ok(scriptMatch);
    let options;
    const script = scriptMatch[1].replace(
        /@Model\.Text\("([^"]+)"\)/g,
        (_, key) => key);

    vm.runInNewContext(script, {
        Vue: function (configuration) { options = configuration; },
        URLSearchParams,
        location: { search: '' },
        document: { querySelector: () => ({ value: 'token' }) },
        fetch
    });

    const messages = [];
    const reviewer = Object.assign({}, options.data, options.methods, {
        $message: {
            success: message => messages.push({ type: 'success', message }),
            error: message => messages.push({ type: 'error', message })
        }
    });
    return { reviewer, messages };
}

function jsonResponse(body, ok = true) {
    return { ok, json: async () => body };
}

test('successful approval immediately removes the row and reloads without cache', async function () {
    const requests = [];
    const { reviewer, messages } = createReviewer(async (url, options) => {
        requests.push({ url, options });
        return jsonResponse({
            success: true,
            data: url.includes('Approve') ? {} : []
        });
    });
    const item = { changeSetId: 'approved-id' };
    reviewer.items = [item, { changeSetId: 'still-pending' }];

    await reviewer.approve(item);

    assert.deepEqual(reviewer.items, []);
    assert.deepEqual(messages, [{ type: 'success', message: 'Reviewer.Approved' }]);
    assert.equal(requests[1].options.cache, 'no-store');
    assert.equal(requests.length, 2);
});

test('approval failures show a localized heading and the server reason', async function () {
    const { reviewer, messages } = createReviewer(async () => jsonResponse({
        success: false,
        errorMessage: 'This ChangeSet is no longer awaiting approval.'
    }));
    reviewer.items = [{ changeSetId: 'already-reviewed' }];

    await reviewer.approve(reviewer.items[0]);

    assert.equal(reviewer.items.length, 1);
    assert.deepEqual(messages, [{
        type: 'error',
        message: 'Reviewer.ApprovalFailed：This ChangeSet is no longer awaiting approval.'
    }]);
});
