const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const { chromium } = require('playwright');

test('hidden workflow task frames do not fetch history until visible again', async t => {
    const site = path.resolve(__dirname, '../../..');
    const browser = await chromium.launch();
    t.after(() => browser.close());
    const page = await browser.newPage();
    await page.setContent('<iframe srcdoc="<div id=app style=height:2000px></div>"></iframe>');
    const frame = page.frames()[1];
    await frame.addScriptTag({ path: path.join(site, 'Senparc.Web/wwwroot/lib/vue/vue.js') });
    await frame.evaluate(() => {
        window.calls = [];
        window.NeuCharWorkflowUi = { unwrap: response => response };
        window.service = {
            async get(url) {
                calls.push(url);
                return { items: [], hasMore: calls.length === 1, nextExecutionLogId: 10 };
            }
        };
    });
    await frame.addScriptTag({ path: path.resolve(site, '../../src/Extensions/Senparc.Xncf.NeuCharWorkflow/wwwroot/js/NeuCharWorkflow/Tasks.js') });
    await page.locator('iframe').evaluate(node => node.style.display = 'none');
    await frame.evaluate(() => window.dispatchEvent(new Event('resize')));
    assert.equal(await frame.evaluate(() => calls.length), 1);
    await page.locator('iframe').evaluate(node => node.style.display = '');
    await frame.evaluate(() => window.scrollTo(0, document.documentElement.scrollHeight));
    await frame.waitForFunction(() => calls.length === 2, null, { timeout: 3000 });
    assert.match(await frame.evaluate(() => calls[1]), /beforeExecutionLogId=10/);
});

test('overflow opens one document without reloading surviving Admin frames', async t => {
    const site = path.resolve(__dirname, '../../..');
    const admin = path.join(site, 'Senparc.Areas.Admin');
    const layout = fs.readFileSync(path.join(admin, 'Areas/Admin/Pages/Shared/_Layout_Vue.cshtml'), 'utf8');
    const tabs = layout.slice(layout.indexOf('<div class="admin-page-tabs"'), layout.indexOf('</el-header>'))
        .replace(/@(?:AR|ViewData)\[[^\]]+\]/g, '').replace(/@@/g, '@');
    const main = layout.slice(layout.indexOf('<el-main class="admin-content"'),
        layout.indexOf('<div class="ifram-wrapper ncf-admin-page-pending"')).replace(/@@/g, '@');
    const browser = await chromium.launch();
    t.after(() => browser.close());
    const page = await browser.newPage();
    const documents = [];
    const requests = [];
    const fonts = [];
    const assets = {
        '/element-icons.woff': 'element-ui_2.13.2/fonts/element-icons.woff',
        '/fontawesome-webfont.woff2': 'font-awesome/fonts/fontawesome-webfont.woff2'
    };
    await page.route('http://admin.test/**', route => {
        const url = new URL(route.request().url());
        if (assets[url.pathname]) {
            fonts.push(new URL(route.request().frame().url()).pathname);
            return route.fulfill({ path: path.join(site, 'Senparc.Web/wwwroot/lib', assets[url.pathname]) });
        }
        if (url.searchParams.has('ncfShell')) {
            return route.fulfill({ contentType: 'text/html', body:
                `<div id="app"><el-container><el-header>${tabs}</el-header>${main}</el-main></el-container></div>` });
        }
        if (url.searchParams.has('handler')) {
            requests.push(url.pathname);
            return route.fulfill({ json: {} });
        }
        documents.push(url.pathname);
        return route.fulfill({ contentType: 'text/html', body:
            `<input><script>
                Promise.all([fetch("?handler=Data"),
                    ...${JSON.stringify(Object.keys(assets))}.map(file => new FontFace('icon', 'url(' + file + ')').load())
                ]).then(() => document.body.id = "ready")
            </script>` });
    });
    await page.goto('http://admin.test/Admin/Index?ncfShell=1');
    for (const file of ['Senparc.Web/wwwroot/lib/vue/vue.js', 'Senparc.Web/wwwroot/lib/vuex.js',
        'Senparc.Web/wwwroot/lib/element-ui_2.13.2/element.js',
        'Senparc.Areas.Admin/wwwroot/js/Admin/store.js', 'Senparc.Areas.Admin/wwwroot/js/Admin/Shared/AdminTabs.js']) {
        await page.addScriptTag({ path: path.join(site, file) });
    }
    const limit = await page.evaluate(() => {
        window.frameLoads = [];
        document.addEventListener('load', event => {
            if (event.target.matches?.('iframe.admin-tab-frame')) frameLoads.push(event.target.dataset.tabId);
        }, true);
        new Vue({ el: '#app' });
        return NcfAdminTabs.MAX_ADMIN_TABS;
    });
    for (let i = 1; i <= limit * 3; i++) {
        if (i === limit + 1) await page.evaluate(() => window.ncfToggleAdminTabPinned('/admin/page2/index'));
        if (i === limit + 3) await page.evaluate(() => window.ncfCloseAdminTab('/admin/page7/index'));
        const url = `/Admin/Page${i}/Index`;
        documents.length = requests.length = fonts.length = 0;
        await page.evaluate(url => {
            frameLoads.length = 0;
            window.previousDocs = new Map([...document.querySelectorAll('iframe')]
                .map(frame => [frame.dataset.tabId, frame.contentDocument]));
            window.ncfOpenAdminPage(url);
        }, url);
        await page.waitForFunction(url => {
            const frames = [...document.querySelectorAll('.admin-tab-frame')];
            return frameLoads.includes(url.toLowerCase()) && frames.some(f => f.contentWindow.location.pathname === url)
                && frames.every(f => f.contentDocument.body?.id === 'ready');
        }, url);
        if (i === 2) await page.frameLocator('iframe:visible').locator('input').fill('draft');
        assert.deepEqual(await page.evaluate(() => [...document.querySelectorAll('iframe')]
            .filter(f => previousDocs.has(f.dataset.tabId) && previousDocs.get(f.dataset.tabId) !== f.contentDocument)
            .map(f => f.dataset.tabId)), []);
        assert.deepEqual(fonts, [url, url]);
        assert.deepEqual(documents, [url]);
        assert.deepEqual(requests, [url]);
        assert.deepEqual(await page.evaluate(() => frameLoads), [url.toLowerCase()]);
    }
    await page.evaluate(() => window.ncfActivateAdminTab('/admin/page2/index'));
    assert.equal(await page.frameLocator('iframe:visible').locator('input').inputValue(), 'draft');
    assert.equal(await page.locator('iframe').count(), limit - 1);
    assert.equal(await page.locator('iframe[data-tab-id="/admin/page2/index"]').count(), 1);
    assert.equal(await page.locator('iframe[data-tab-id="/admin/page7/index"]').count(), 0);
    await page.evaluate(() => {
        frameLoads.length = 0;
        window.ncfRefreshActiveAdminTab();
    });
    await page.waitForFunction(() => frameLoads.length > 0);
    assert.deepEqual(await page.evaluate(() => frameLoads), ['/admin/page2/index']);
    assert.equal(await page.frameLocator('iframe:visible').locator('input').inputValue(), '');
});
