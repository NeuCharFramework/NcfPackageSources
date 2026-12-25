const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

const scriptPath = path.resolve(
    __dirname,
    '../../../Senparc.Areas.Admin/wwwroot/js/Admin/global.js');
const script = fs.readFileSync(scriptPath, 'utf8');

function createMonitorContext() {
    let nowMs = 1_000_000;
    let timerId = 0;
    const timers = new Map();
    const listeners = new Map();
    let confirmCount = 0;

    class TestDate extends Date {
        static now() {
            return nowMs;
        }
    }

    const app = {
        $confirm() {
            confirmCount += 1;
            return new Promise(() => { });
        }
    };
    const document = {
        body: { classList: { contains() { return false; } } }
    };
    const service = {
        get() {
            return Promise.resolve({
                data: {
                    success: true,
                    data: {
                        expiresUtc: new TestDate(nowMs + 4 * 60 * 1000).toISOString()
                    }
                }
            });
        }
    };
    const window = {
        top: null,
        location: { pathname: '/Admin/Index' },
        service,
        addEventListener(name, handler) {
            listeners.set(name, handler);
        }
    };
    window.top = window;

    const context = vm.createContext({
        window,
        document,
        service,
        app,
        Vue: { prototype: {} },
        ncfT(value) { return value; },
        Date: TestDate,
        Promise,
        Number,
        String,
        Math,
        Object,
        setTimeout(callback, delay) {
            const id = ++timerId;
            timers.set(id, { callback, delay });
            return id;
        },
        clearTimeout(id) {
            timers.delete(id);
        },
        setInterval() {
            return ++timerId;
        },
        escape(value) {
            return value;
        }
    });

    return {
        context,
        timers,
        listeners,
        get confirmCount() {
            return confirmCount;
        },
        advance(ms) {
            nowMs += ms;
        }
    };
}

async function flushPromises() {
    await Promise.resolve();
    await Promise.resolve();
}

test('session expiry prompt waits for the initial admin page render to settle', async () => {
    const harness = createMonitorContext();
    vm.runInContext(script, harness.context, { filename: scriptPath });

    harness.context.window.ncfStartSessionMonitor();
    await flushPromises();

    const scheduled = [...harness.timers.values()];
    assert.equal(scheduled.length, 1);
    assert.ok(scheduled[0].delay >= 5000);
    assert.equal(harness.confirmCount, 0);

    harness.advance(5000);
    scheduled[0].callback();
    assert.equal(harness.confirmCount, 1);
});

test('session expiry prompt is postponed when the active admin tab changes', async () => {
    const harness = createMonitorContext();
    vm.runInContext(script, harness.context, { filename: scriptPath });

    harness.context.window.ncfStartSessionMonitor();
    await flushPromises();
    harness.advance(5000);

    harness.listeners.get('ncf-admin-tabs-changed')({
        detail: { activeId: '/admin/weixinmanager/media' }
    });
    harness.advance(2999);
    const reminderBeforeSettle = [...harness.timers.values()][0];
    reminderBeforeSettle.callback();
    assert.equal(harness.confirmCount, 0);

    harness.advance(1);
    const reminderAfterSettle = [...harness.timers.values()][0];
    reminderAfterSettle.callback();
    assert.equal(harness.confirmCount, 1);
});
