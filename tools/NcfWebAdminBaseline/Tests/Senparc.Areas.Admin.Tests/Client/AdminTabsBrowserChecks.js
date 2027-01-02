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
        'Senparc.Areas.Admin/wwwroot/js/Admin/store.js',
        'Senparc.Areas.Admin/wwwroot/js/Admin/Shared/AdminModuleColor.js',
        'Senparc.Areas.Admin/wwwroot/js/Admin/Shared/AdminTabs.js']) {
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
    const pinnedTabOrder = await page.evaluate(() => {
        const pinned = document.querySelector('.admin-page-tabs-pinned .admin-page-tab');
        const arrow = document.querySelector('.admin-page-tabs-scroll-left');
        const activeArea = document.querySelector('.admin-page-tabs-scroller .admin-page-tab');
        return {
            pinnedRight: pinned.getBoundingClientRect().right,
            arrowLeft: arrow.getBoundingClientRect().left,
            arrowRight: arrow.getBoundingClientRect().right,
            activeAreaLeft: activeArea.getBoundingClientRect().left
        };
    });
    assert.ok(pinnedTabOrder.pinnedRight <= pinnedTabOrder.arrowLeft);
    assert.ok(pinnedTabOrder.arrowRight <= pinnedTabOrder.activeAreaLeft);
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

    const splitIds = await page.evaluate(() => {
        const state = Store.state.adminTabs;
        const unselected = state.tabs.filter(tab => !tab.isShell && tab.id !== state.activeId);
        window.splitFrameDocs = new Map([...document.querySelectorAll('iframe.admin-tab-frame')]
            .map(frame => [frame.dataset.tabId, frame.contentDocument]));
        return {
            activeId: state.activeId,
            splitTargetId: unselected[unselected.length - 1].id,
            otherId: unselected[unselected.length - 2].id
        };
    });
    await page.locator(`.admin-page-tab[data-tab-id="${splitIds.splitTargetId}"]`).click({ button: 'right' });
    await page.getByRole('menuitem', { name: '在左右分栏中打开' }).click();
    await page.waitForFunction(() => document.querySelectorAll('.admin-page-tab-split-beam').length === 1);
    const splitBeam = await page.locator('.admin-page-tab-split-beam').evaluate(beam => {
        const bounds = beam.getBoundingClientRect();
        const tab = beam.parentElement;
        const tabBounds = tab.getBoundingClientRect();
        return {
            anchoredToLeftTab: tab.classList.contains('is-split-left'),
            width: bounds.width,
            height: bounds.height,
            startsAtAccentBand: Math.abs(bounds.bottom - tabBounds.top) < 1,
            midpointGlow: getComputedStyle(beam, '::before').backgroundImage,
            verticalBeam: getComputedStyle(beam, '::after').backgroundImage,
            midpointUsesTabColors: !getComputedStyle(beam, '::before').backgroundImage.includes('128, 132, 180'),
            beamWidth: getComputedStyle(beam, '::after').width
        };
    });
    assert.equal(splitBeam.anchoredToLeftTab, true);
    assert.equal(splitBeam.width, 14);
    assert.equal(splitBeam.height, 18);
    assert.equal(splitBeam.startsAtAccentBand, true);
    assert.match(splitBeam.midpointGlow, /radial-gradient/);
    assert.match(splitBeam.verticalBeam, /linear-gradient/);
    assert.equal(splitBeam.midpointUsesTabColors, true);
    assert.equal(splitBeam.beamWidth, '2px');
    await page.locator('.admin-tab-split-divider').hover();
    const splitGlow = await page.locator('.admin-tab-split-divider').evaluate(divider => {
        const state = Store.state.adminTabs;
        const leftTab = state.tabs.find(tab => tab.id === state.splitLeftId);
        const rightTab = state.tabs.find(tab => tab.id === state.splitRightId);
        const line = divider.querySelector('span');
        const lineStyle = getComputedStyle(line);
        const leftWing = getComputedStyle(divider, '::before');
        const rightWing = getComputedStyle(divider, '::after');
        const dividerBounds = divider.getBoundingClientRect();
        const lineBounds = line.getBoundingClientRect();
        return {
            leftColor: getComputedStyle(divider).getPropertyValue('--admin-tab-split-left-color').trim(),
            rightColor: getComputedStyle(divider).getPropertyValue('--admin-tab-split-right-color').trim(),
            expectedLeftColor: leftTab.accentColor,
            expectedRightColor: rightTab.accentColor,
            animation: lineStyle.animationDuration,
            animationName: lineStyle.animationName,
            fillMode: lineStyle.animationFillMode,
            gradient: lineStyle.backgroundImage,
            shadow: lineStyle.boxShadow,
            leftWingGradient: leftWing.backgroundImage,
            rightWingGradient: rightWing.backgroundImage,
            leftWingWidth: parseFloat(leftWing.width),
            rightWingWidth: parseFloat(rightWing.width),
            leftWingHeight: parseFloat(leftWing.height),
            rightWingHeight: parseFloat(rightWing.height),
            leftWingRight: parseFloat(leftWing.right),
            rightWingLeft: parseFloat(rightWing.left),
            leftWingOpacity: leftWing.opacity,
            rightWingOpacity: rightWing.opacity,
            leftWingAnimation: leftWing.animationName,
            rightWingAnimation: rightWing.animationName,
            leftWingTransform: leftWing.transform,
            rightWingTransform: rightWing.transform,
            leftWingAnimationProperty: leftWing.animation,
            rightWingAnimationProperty: rightWing.animation,
            leftWingZIndex: leftWing.zIndex,
            rightWingZIndex: rightWing.zIndex,
            leftWingInnerEdge: parseFloat(leftWing.right),
            rightWingInnerEdge: parseFloat(rightWing.left),
            leftWingEdgeX: dividerBounds.width - parseFloat(leftWing.right),
            rightWingEdgeX: parseFloat(rightWing.left),
            lineLeftX: lineBounds.left - dividerBounds.left,
            lineRightX: lineBounds.right - dividerBounds.left,
            dividerCenter: dividerBounds.width / 2,
            lineZIndex: lineStyle.zIndex,
            viewportWidth: window.innerWidth,
            dividerWidth: dividerBounds.width,
            lineWidth: lineBounds.width,
            lineCenterX: lineBounds.left + lineBounds.width / 2,
            dividerCenterX: dividerBounds.left + dividerBounds.width / 2
        };
    });
    assert.equal(splitGlow.leftColor, splitGlow.expectedLeftColor);
    assert.equal(splitGlow.rightColor, splitGlow.expectedRightColor);
    assert.equal(splitGlow.animation, '3.5s');
    assert.equal(splitGlow.animationName, 'admin-tab-split-divider-glow');
    assert.equal(splitGlow.fillMode, 'forwards');
    assert.match(splitGlow.gradient, /linear-gradient\(90deg/);
    assert.notEqual(splitGlow.shadow, 'none');
    assert.match(splitGlow.leftWingGradient, /linear-gradient\((?:to right|90deg)/);
    assert.match(splitGlow.rightWingGradient, /linear-gradient\((?:to left|270deg)/);
    for (const stop of ['0%', '10%', '90%', '95%', '97%', '99%', '99.7%', '100%']) {
        assert.ok(splitGlow.leftWingGradient.includes(stop), `Left glow must include the ${stop} stop.`);
        assert.ok(splitGlow.rightWingGradient.includes(stop), `Right glow must include the ${stop} stop.`);
    }
    assert.match(splitGlow.leftWingGradient, /rgba\(0, 0, 0, 0\) 0%, .*\/ 0\.05\) 10%/);
    assert.match(splitGlow.rightWingGradient, /rgba\(0, 0, 0, 0\) 0%, .*\/ 0\.05\) 10%/);
    assert.match(splitGlow.leftWingGradient, /\/ 0\.75\) 90%, .*\/ 0\.85\) 95%, .*\/ 0\.94\) 97%, .*\/ 0\.985\) 99%, .*\/ 0\.9975\) 99\.7%, rgb\(/);
    assert.match(splitGlow.rightWingGradient, /\/ 0\.75\) 90%, .*\/ 0\.85\) 95%, .*\/ 0\.94\) 97%, .*\/ 0\.985\) 99%, .*\/ 0\.9975\) 99\.7%, rgb\(/);
    assert.equal(splitGlow.leftWingOpacity, '1');
    assert.equal(splitGlow.rightWingOpacity, '1');
    assert.equal(splitGlow.leftWingAnimation, 'admin-tab-split-divider-wing-glow');
    assert.equal(splitGlow.rightWingAnimation, 'admin-tab-split-divider-wing-glow');
    assert.match(splitGlow.leftWingAnimationProperty, /opacity 3\.5s/);
    assert.match(splitGlow.rightWingAnimationProperty, /opacity 3\.5s/);
    assert.equal(splitGlow.leftWingTransform, 'none');
    assert.equal(splitGlow.rightWingTransform, 'none');
    assert.ok(parseInt(splitGlow.lineZIndex, 10) > parseInt(splitGlow.leftWingZIndex, 10));
    assert.ok(parseInt(splitGlow.lineZIndex, 10) > parseInt(splitGlow.rightWingZIndex, 10));
    assert.ok(Math.abs(splitGlow.leftWingWidth / splitGlow.viewportWidth - 0.075) < 0.001);
    assert.ok(Math.abs(splitGlow.rightWingWidth / splitGlow.viewportWidth - 0.075) < 0.001);
    assert.ok(Math.abs(splitGlow.leftWingEdgeX - splitGlow.lineRightX) < 1);
    assert.ok(Math.abs(splitGlow.rightWingEdgeX - splitGlow.lineLeftX) < 1);
    assert.equal(splitGlow.lineWidth, 2);
    assert.ok(Math.abs(splitGlow.lineCenterX - splitGlow.dividerCenterX) < 1);
    assert.deepEqual(await page.evaluate(() => {
        const state = Store.state.adminTabs;
        return {
            activeId: state.activeId,
            pair: [state.splitLeftId, state.splitRightId].sort(),
            shown: [...document.querySelectorAll('iframe.admin-tab-frame')]
                .filter(frame => frame.style.display !== 'none')
                .map(frame => frame.dataset.tabId)
                .sort(),
            reloaded: [...document.querySelectorAll('iframe.admin-tab-frame')]
                .filter(frame => splitFrameDocs.has(frame.dataset.tabId)
                    && splitFrameDocs.get(frame.dataset.tabId) !== frame.contentDocument)
                .map(frame => frame.dataset.tabId)
        };
    }), {
        activeId: splitIds.splitTargetId,
        pair: [splitIds.activeId, splitIds.splitTargetId].sort(),
        shown: [splitIds.activeId, splitIds.splitTargetId].sort(),
        reloaded: []
    });

    await page.locator(`.admin-page-tab[data-tab-id="${splitIds.otherId}"] .admin-page-tab-main`).click();
    await page.waitForFunction(() => !Store.state.adminTabs.splitActive
        && !!Store.state.adminTabs.splitLeftId);
    await page.locator(`.admin-page-tab[data-tab-id="${splitIds.splitTargetId}"] .admin-page-tab-main`).click();
    await page.waitForFunction(() => Store.state.adminTabs.splitActive);
    const fixedTabId = await page.evaluate(() => Store.state.adminTabs.splitRightId);
    await page.locator(`.admin-page-tab[data-tab-id="${fixedTabId}"] .admin-page-tab-main`).hover();
    await page.getByRole('button', { name: '固定右侧' }).click();
    await page.evaluate(() => window.ncfOpenAdminPage('/Admin/TabFeatureCheck/Index', 'Feature check'));
    await page.waitForFunction(() => document.querySelector(
        'iframe[data-tab-id="/admin/tabfeaturecheck/index"]')?.contentDocument.body?.id === 'ready');
    assert.deepEqual(await page.evaluate(() => ({
        fixed: Store.state.adminTabs.splitPinnedId,
        left: Store.state.adminTabs.splitLeftId,
        right: Store.state.adminTabs.splitRightId
    })), {
        fixed: fixedTabId,
        left: '/admin/tabfeaturecheck/index',
        right: fixedTabId
    });

    await page.addStyleTag({
        content: fs.readFileSync(path.join(admin, 'wwwroot/css/Admin/Shared/layout.css'), 'utf8')
    });
    await page.evaluate(() => {
        const content = document.querySelector('.admin-content');
        content.style.width = '1200px';
        content.style.height = '600px';
    });
    const divider = page.locator('.admin-tab-split-divider');
    await divider.waitFor();
    const bounds = await divider.boundingBox();
    const area = await page.locator('.admin-content').boundingBox();
    const ratioBefore = await page.evaluate(() => Store.state.adminTabs.splitRatio);
    await page.mouse.move(bounds.x + bounds.width / 2, bounds.y + bounds.height / 2);
    await page.mouse.down();
    await page.mouse.move(area.x + 80, area.y + area.height / 2);
    await page.mouse.move(area.x + area.width - 80, area.y + area.height / 2);
    await page.mouse.up();
    const ratioAfter = await page.evaluate(() => Store.state.adminTabs.splitRatio);
    assert.notEqual(ratioAfter, ratioBefore);
    assert.equal(await page.evaluate(() => {
        return JSON.parse(sessionStorage.getItem('ncf.admin.pageTabs')).splitGroups
            .find(group => group.fixedId === Store.state.adminTabs.splitPinnedId).ratio;
    }), ratioAfter);

    await page.evaluate(() => {
        const state = Store.state.adminTabs;
        const groupedIds = new Set(state.splitGroups.flatMap(group => [group.leftId, group.rightId]));
        const tabs = state.tabs;
        const secondGroupIndex = tabs.findIndex((tab, index) => index < tabs.length - 1
            && !tab.isShell
            && !groupedIds.has(tab.id)
            && !tabs[index + 1].isShell
            && !groupedIds.has(tabs[index + 1].id));
        if (secondGroupIndex < 0) throw new Error('Expected two ungrouped adjacent tabs for the second split group.');
        state.splitGroups.push({
            leftId: tabs[secondGroupIndex].id,
            rightId: tabs[secondGroupIndex + 1].id,
            fixedId: '',
            ratio: 50
        });
    });
    await page.waitForFunction(() => document.querySelectorAll('.admin-page-tab-split-beam').length
        === Store.state.adminTabs.splitGroups.length);
    assert.deepEqual(await page.evaluate(() => {
        return [...document.querySelectorAll('.admin-page-tab-split-beam')]
            .map(beam => beam.closest('.admin-page-tab').dataset.tabId)
            .sort();
    }), await page.evaluate(() => Store.state.adminTabs.splitGroups.map(group => group.leftId).sort()));
});
