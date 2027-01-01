const assert = require('node:assert/strict');
const test = require('node:test');
const tabs = require('../../../Senparc.Areas.Admin/wwwroot/js/Admin/Shared/AdminTabs.js');
const moduleColor = require('../../../Senparc.Areas.Admin/wwwroot/js/Admin/Shared/AdminModuleColor.js');

const origin = 'http://ncf.local';
const shellHref = origin + '/Admin/Index?ncfShell=1';

function initial(extra) {
    return tabs.createInitialState(Object.assign({
        shellHref: shellHref,
        homeTitle: '首页',
        untitledTitle: '未命名页面',
        now: 10
    }, extra || {}));
}

test('后台地址会去掉外壳参数，并忽略参数顺序', function () {
    const left = tabs.parseAdminUrl('/Admin/Menu/Index?b=2&embedded=1&a=1', shellHref);
    const right = tabs.parseAdminUrl(origin + '/Admin/Menu/Index?a=1&b=2&ncfTab=1', shellHref);
    assert.equal(left.id, right.id);
    assert.equal(left.id, '/admin/menu/index?a=1&b=2');
    assert.equal(left.frameUrl, '/Admin/Menu/Index?a=1&b=2&embedded=1&ncfTab=1');
    assert.equal(left.hijack, true);
});

test('/Admin 与首页是同一个标签', function () {
    const home = tabs.parseAdminUrl('/Admin', shellHref);
    const index = tabs.parseAdminUrl('/Admin/Index/', shellHref);
    assert.equal(home.id, '/admin/index');
    assert.equal(home.id, index.id);
});

test('XNCF URLs resolve module UIDs from uid or moduleUid query parameters', function () {
    assert.equal(
        tabs.moduleUidFromUrl('/Admin/XncfModule/Start?uid=module-a', shellHref),
        'module-a');
    assert.equal(
        tabs.moduleUidFromUrl('/Admin/NeuCharPivot/Access?moduleUid=module-b', shellHref),
        'module-b');
    assert.equal(
        tabs.moduleUidFromUrl('/Admin/XncfModule/Start?uid=undefined', shellHref),
        '');
});

test('登录、外链和 Razor handler 不进入标签', function () {
    assert.equal(tabs.parseAdminUrl('/Admin/Login?handler=Logout', shellHref), null);
    assert.equal(tabs.parseAdminUrl('https://example.com/Admin/Index', shellHref), null);
    const handler = tabs.parseAdminUrl('/Admin/Index?handler=Export', shellHref);
    assert.equal(handler.hijack, false);
});

test('直接打开的页面会成为活动标签，首页仍保留', function () {
    const state = initial({
        openUrl: '/Admin/Role/Index?id=8'
    });
    assert.equal(state.enabled, true);
    assert.equal(state.shellId, '/admin/index');
    assert.equal(state.activeId, '/admin/role/index?id=8');
    assert.equal(state.tabs.length, 2);
    assert.equal(state.tabs[0].isShell, true);
    assert.equal(state.tabs[1].loaded, true);
    assert.equal(state.tabs[1].frameUrl.includes('embedded=1'), true);
});

test('已经打开的地址只切换标签，不新增', function () {
    const state = initial();
    const first = tabs.openTab(state, '/Admin/Menu/Index', '菜单', 12, 20, shellHref);
    const second = tabs.openTab(first.state, '/admin/menu/index/', '菜单', 12, 30, shellHref);
    assert.equal(second.handled, true);
    assert.equal(second.state.tabs.length, 2);
    assert.equal(second.state.activeId, '/admin/menu/index');
    assert.equal(second.tab.loaded, true);
    assert.equal(second.tab.openedAt, 20);
});

test('关闭当前标签后切到相邻标签，最后一个标签不能关闭', function () {
    let state = initial();
    state = tabs.openTab(state, '/Admin/Menu/Index', '菜单', 1, 20, shellHref).state;
    state = tabs.openTab(state, '/Admin/Role/Index', '角色', 2, 30, shellHref).state;
    const closed = tabs.closeTab(state, '/admin/role/index');
    assert.equal(closed.activeId, '/admin/menu/index');
    assert.equal(closed.tabs.some(function (tab) { return tab.id === '/admin/role/index'; }), false);
    const only = tabs.closeTab(initial(), '/admin/index');
    assert.equal(only.tabs.length, 1);
});

test('分栏会保留两个已加载的页面，并在普通标签切换时退出分栏', function () {
    let state = initial();
    state = tabs.openTab(state, '/Admin/First/Index', '第一个', 1, 20, shellHref).state;
    state = tabs.openTab(state, '/Admin/Second/Index', '第二个', 2, 30, shellHref).state;
    state = tabs.openTab(state, '/Admin/Third/Index', '第三个', 3, 40, shellHref).state;

    const split = tabs.splitTabs(state, '/admin/second/index').state;
    assert.equal(split.splitLeftId, '/admin/third/index');
    assert.equal(split.splitRightId, '/admin/second/index');
    assert.equal(split.tabs.find(function (tab) { return tab.id === split.splitLeftId; }).loaded, true);
    assert.equal(split.tabs.find(function (tab) { return tab.id === split.splitRightId; }).loaded, true);
    assert.deepEqual(split.tabs.slice(2).map(function (tab) { return tab.id; }), [
        '/admin/third/index',
        '/admin/second/index'
    ]);

    const switched = tabs.activateTab(split, '/admin/first/index');
    assert.equal(switched.activeId, '/admin/first/index');
    assert.equal(switched.splitLeftId, '/admin/third/index');
    assert.equal(switched.splitRightId, '/admin/second/index');
    assert.equal(switched.splitActive, false);
    const restored = tabs.activateTab(switched, split.splitLeftId);
    assert.equal(restored.splitActive, true);
    assert.equal(restored.splitLeftId, split.splitLeftId);
    assert.equal(restored.splitRightId, split.splitRightId);
});

test('固定右侧分栏后激活或打开其他标签会替换左侧，不改变固定方向', function () {
    let state = initial();
    state = tabs.openTab(state, '/Admin/First/Index', '第一个', 1, 20, shellHref).state;
    state = tabs.openTab(state, '/Admin/Second/Index', '第二个', 2, 30, shellHref).state;
    state = tabs.openTab(state, '/Admin/Third/Index', '第三个', 3, 40, shellHref).state;

    state = tabs.splitTabs(state, '/admin/second/index').state;
    const pinned = tabs.toggleSplitPinned(state, state.splitRightId);
    state = pinned.state;
    assert.equal(pinned.pinned, true);
    assert.equal(state.splitPinnedId, '/admin/second/index');
    assert.equal(state.splitLeftId, '/admin/third/index');
    assert.equal(state.splitRightId, '/admin/second/index');

    state = tabs.activateTab(state, '/admin/first/index');
    assert.equal(state.splitLeftId, '/admin/first/index');
    assert.equal(state.splitRightId, '/admin/second/index');

    state = tabs.openTab(state, '/Admin/Fourth/Index', '第四个', 4, 50, shellHref).state;
    assert.equal(state.splitLeftId, '/admin/fourth/index');
    assert.equal(state.splitRightId, '/admin/second/index');
    assert.equal(state.activeId, '/admin/fourth/index');
});

test('分栏组合固定会同时固定两个标签，分栏前固定任意一项会固定整个组合', function () {
    let state = initial();
    state = tabs.openTab(state, '/Admin/First/Index', '第一个', 1, 20, shellHref).state;
    state = tabs.openTab(state, '/Admin/Second/Index', '第二个', 2, 30, shellHref).state;
    state = tabs.toggleTabPinned(state, '/admin/first/index').state;
    state = tabs.splitTabs(state, '/admin/first/index').state;

    let members = state.tabs.filter(function (tab) {
        return tab.id === state.splitLeftId || tab.id === state.splitRightId;
    });
    assert.deepEqual(members.map(function (tab) { return tab.pinned; }), [true, true]);

    const unpinned = tabs.toggleTabPinned(state, state.splitRightId);
    members = unpinned.state.tabs.filter(function (tab) {
        return tab.id === unpinned.state.splitLeftId || tab.id === unpinned.state.splitRightId;
    });
    assert.equal(unpinned.pinned, false);
    assert.deepEqual(members.map(function (tab) { return tab.pinned; }), [false, false]);

    const pinned = tabs.toggleTabPinned(unpinned.state, unpinned.state.splitLeftId);
    members = pinned.state.tabs.filter(function (tab) {
        return tab.id === pinned.state.splitLeftId || tab.id === pinned.state.splitRightId;
    });
    assert.equal(pinned.pinned, true);
    assert.deepEqual(members.map(function (tab) { return tab.pinned; }), [true, true]);
});

test('多个分栏组合会保留为独立标签，点击任一成员可恢复对应组合', function () {
    let state = initial();
    for (let i = 1; i <= 4; i++) {
        state = tabs.openTab(state, '/Admin/Pair' + i + '/Index', '页面' + i, i, 20 + i, shellHref).state;
    }
    state = tabs.activateTab(state, '/admin/pair2/index');
    state = tabs.splitTabs(state, '/admin/pair1/index').state;
    const firstGroup = { leftId: state.splitLeftId, rightId: state.splitRightId };

    state = tabs.activateTab(state, '/admin/pair3/index');
    assert.equal(state.splitActive, false);
    state = tabs.activateTab(state, '/admin/pair4/index');
    state = tabs.splitTabs(state, '/admin/pair4/index').state;
    assert.equal(state.splitGroups.length, 2);

    state = tabs.activateTab(state, firstGroup.leftId);
    assert.equal(state.splitActive, true);
    assert.deepEqual([state.splitLeftId, state.splitRightId], [firstGroup.leftId, firstGroup.rightId]);
    state = tabs.activateTab(state, '/admin/pair3/index');
    assert.deepEqual([state.splitLeftId, state.splitRightId].sort(), [
        '/admin/pair3/index',
        '/admin/pair4/index'
    ]);
});

test('调整分栏比例会保存到当前组合并在重新进入时恢复', function () {
    let state = initial();
    for (let i = 1; i <= 4; i++) {
        state = tabs.openTab(state, '/Admin/Pair' + i + '/Index', '页面' + i, i, 20 + i, shellHref).state;
    }

    state = tabs.activateTab(state, '/admin/pair2/index');
    state = tabs.splitTabs(state, '/admin/pair1/index').state;
    const firstGroup = { leftId: state.splitLeftId, rightId: state.splitRightId };
    state = tabs.activateTab(state, '/admin/pair3/index');
    state = tabs.splitTabs(state, '/admin/pair4/index').state;

    state = tabs.activateTab(state, firstGroup.leftId);
    tabs.setSplitRatio(state, 63);
    assert.equal(state.splitGroups.find(function (group) {
        return group.leftId === firstGroup.leftId && group.rightId === firstGroup.rightId;
    }).ratio, 63);

    state = tabs.activateTab(state, '/admin/pair3/index');
    state = tabs.activateTab(state, firstGroup.leftId);
    assert.equal(state.splitRatio, 63);
});

test('活动分栏显示两侧面包屑，悬停组合外标签时只显示该标签', function () {
    const state = {
        activeId: 'left',
        splitActive: true,
        splitLeftId: 'left',
        splitRightId: 'right',
        hoveredTabId: ''
    };

    assert.equal(tabs.isTabCrumbVisible(state, 'left'), true);
    assert.equal(tabs.isTabCrumbVisible(state, 'right'), true);
    assert.equal(tabs.isTabCrumbVisible(state, 'other'), false);

    state.hoveredTabId = 'right';
    assert.equal(tabs.isTabCrumbVisible(state, 'left'), true);
    assert.equal(tabs.isTabCrumbVisible(state, 'right'), true);

    state.hoveredTabId = 'other';
    assert.equal(tabs.isTabCrumbVisible(state, 'left'), false);
    assert.equal(tabs.isTabCrumbVisible(state, 'right'), false);
    assert.equal(tabs.isTabCrumbVisible(state, 'other'), true);
});

test('已有固定分栏时点击另一个分栏组合会切换到该组合，不替换它的成员', function () {
    let state = initial();
    for (let i = 1; i <= 4; i++) {
        state = tabs.openTab(state, '/Admin/Pair' + i + '/Index', '页面' + i, i, 20 + i, shellHref).state;
    }
    state = tabs.activateTab(state, '/admin/pair2/index');
    state = tabs.splitTabs(state, '/admin/pair1/index').state;
    const firstLeft = state.splitLeftId;
    const firstRight = state.splitRightId;
    state = tabs.activateTab(state, '/admin/pair3/index');
    state = tabs.activateTab(state, '/admin/pair4/index');
    state = tabs.splitTabs(state, '/admin/pair4/index').state;
    assert.equal(state.splitGroups.length, 2);

    state = tabs.toggleSplitPinned(state, firstLeft).state;
    state = tabs.activateTab(state, firstLeft);
    assert.equal(state.splitLeftId, firstLeft);
    assert.equal(state.splitRightId, firstRight);
    assert.equal(state.splitPinnedId, firstLeft);
    state = tabs.activateTab(state, '/admin/pair3/index');
    assert.deepEqual([state.splitLeftId, state.splitRightId].sort(), [
        '/admin/pair3/index',
        '/admin/pair4/index'
    ]);
    assert.equal(state.splitPinnedId, '');
});

test('分栏比例持久化时有边界，退出分栏会清除固定侧', function () {
    let state = initial();
    state = tabs.openTab(state, '/Admin/First/Index', '第一个', 1, 20, shellHref).state;
    state = tabs.openTab(state, '/Admin/Second/Index', '第二个', 2, 30, shellHref).state;
    state = tabs.splitTabs(state, '/admin/first/index').state;
    state = tabs.toggleSplitPinned(state, state.splitLeftId).state;
    state.splitRatio = 99;

    const restored = initial({
        storedTabs: state.tabs.filter(function (tab) { return !tab.isShell; }),
        activeId: state.activeId,
        splitLeftId: state.splitLeftId,
        splitRightId: state.splitRightId,
        splitPinnedId: state.splitPinnedId,
        splitRatio: state.splitRatio
    });
    assert.equal(restored.splitRatio, 76);
    const exited = tabs.exitSplit(restored);
    assert.equal(exited.splitPinnedId, '');
    assert.equal(exited.splitLeftId, '');
    assert.equal(exited.splitRightId, '');
});

test('不同固定状态的分栏标签在显示顺序中仍保持相邻', function () {
    let state = initial();
    state = tabs.openTab(state, '/Admin/First/Index', '第一个', 1, 20, shellHref).state;
    state = tabs.openTab(state, '/Admin/Second/Index', '第二个', 2, 30, shellHref).state;
    state = tabs.toggleTabPinned(state, '/admin/first/index').state;
    state = tabs.splitTabs(state, '/admin/first/index').state;

    const leftIndex = state.tabs.findIndex(function (tab) { return tab.id === state.splitLeftId; });
    const rightIndex = state.tabs.findIndex(function (tab) { return tab.id === state.splitRightId; });
    assert.equal(state.tabs[leftIndex].pinned, true);
    assert.equal(state.tabs[rightIndex].pinned, true);
    assert.equal(rightIndex, leftIndex + 1);
});

test('拖动排序只影响同一分组，分栏标签作为一组移动', function () {
    let state = initial();
    state = tabs.openTab(state, '/Admin/First/Index', '第一个', 1, 20, shellHref).state;
    state = tabs.openTab(state, '/Admin/Second/Index', '第二个', 2, 30, shellHref).state;
    state = tabs.openTab(state, '/Admin/Third/Index', '第三个', 3, 40, shellHref).state;

    let reordered = tabs.reorderTab(state, '/admin/first/index', '/admin/third/index', true);
    assert.deepEqual(reordered.tabs.map(function (tab) { return tab.id; }), [
        '/admin/index',
        '/admin/second/index',
        '/admin/third/index',
        '/admin/first/index'
    ]);

    state = tabs.splitTabs(state, '/admin/second/index').state;
    reordered = tabs.reorderTab(state, state.splitLeftId, '/admin/first/index', true);
    const ids = reordered.tabs.map(function (tab) { return tab.id; });
    assert.equal(ids.indexOf(reordered.splitRightId), ids.indexOf(reordered.splitLeftId) + 1);
});

test('首页在标签状态中保持第一，并且不能关闭', function () {
    let state = initial();
    state = tabs.openTab(state, '/Admin/Menu/Index', '菜单', 1, 20, shellHref).state;
    state = tabs.openTab(state, '/Admin/Index', '控制台', 2, 30, shellHref).state;
    assert.equal(state.tabs[0].isShell, true);
    assert.equal(state.tabs[0].title, '首页');
    const closed = tabs.closeTab(state, state.shellId);
    assert.equal(closed.tabs[0].id, state.shellId);
    assert.equal(closed.tabs.length, state.tabs.length);
    assert.equal(closed.activeId, state.shellId);
});

test('固定标签最多三个，并且固定标签不会被标签上限淘汰', function () {
    let state = initial();
    for (let i = 0; i < 4; i++) {
        state = tabs.openTab(state, '/Admin/Pinned/Item?id=' + i, '固定' + i, i, i + 1, shellHref).state;
    }

    for (let i = 0; i < 3; i++) {
        const result = tabs.toggleTabPinned(state, '/admin/pinned/item?id=' + i);
        assert.equal(result.limitReached, false);
        state = result.state;
    }
    const rejected = tabs.toggleTabPinned(state, '/admin/pinned/item?id=3');
    assert.equal(rejected.limitReached, true);
    assert.equal(rejected.changed, false);
    assert.equal(state.tabs.filter(function (tab) { return tab.pinned; }).length, 3);

    for (let i = 4; i < tabs.MAX_ADMIN_TABS + 2; i++) {
        state = tabs.openTab(state, '/Admin/Other/Item?id=' + i, '页面' + i, i, i + 10, shellHref).state;
    }
    assert.equal(state.tabs.some(function (tab) { return tab.id === '/admin/pinned/item?id=0'; }), true);
});

test('关闭除此之外的标签时保留首页和固定标签', function () {
    let state = initial();
    state = tabs.openTab(state, '/Admin/Pinned/Index', '固定', 1, 20, shellHref).state;
    state = tabs.toggleTabPinned(state, '/admin/pinned/index').state;
    state = tabs.openTab(state, '/Admin/Keep/Index', '当前', 2, 30, shellHref).state;
    state = tabs.openTab(state, '/Admin/Close/Index', '关闭', 3, 40, shellHref).state;

    const closed = tabs.closeOtherTabs(state, '/admin/keep/index');
    assert.equal(closed.activeId, '/admin/keep/index');
    assert.equal(closed.tabs.some(function (tab) { return tab.isShell; }), true);
    assert.equal(closed.tabs.some(function (tab) { return tab.pinned; }), true);
    assert.equal(closed.tabs.some(function (tab) { return tab.id === '/admin/close/index'; }), false);
});

test('双击标签切换最大化状态并自动激活目标标签', function () {
    let state = initial();
    state = tabs.openTab(state, '/Admin/First/Index', '第一个', 1, 20, shellHref).state;
    state = tabs.openTab(state, '/Admin/Second/Index', '第二个', 2, 30, shellHref).state;

    state = tabs.toggleTabMaximized(state, '/admin/first/index');
    assert.equal(state.maximized, true);
    assert.equal(state.maximizedTabId, '/admin/first/index');
    assert.equal(state.activeId, '/admin/first/index');
    assert.equal(state.tabs.find(function (tab) { return tab.id === state.activeId; }).loaded, true);

    state = tabs.toggleTabMaximized(state, '/admin/first/index');
    assert.equal(state.maximized, false);
    assert.equal(state.maximizedTabId, '');
});

test('菜单名称会回填到相同地址的标签', function () {
    const state = tabs.openTab(initial(), '/Admin/Menu/Index', 'Menu', null, 20, shellHref).state;
    const applied = tabs.applyMenuTitles(state, [
        { id: 7, menuName: '系统', url: '', children: [
            { id: 9, menuName: '菜单管理', url: '/Admin/Menu/Index', children: [] }
        ] }
    ], shellHref);
    assert.equal(applied.activeTab.title, '菜单管理');
    assert.equal(applied.activeTab.menuIndex, '9');
});

test('首页标签会保留从 XNCF 模块到上级菜单的面包屑路径', function () {
    const url = '/Admin/XncfModule/Home?uid=media';
    const state = tabs.openTab(initial(), url, '首页', null, 20, shellHref).state;
    const applied = tabs.applyMenuTitles(state, [
        {
            id: 'module-media',
            menuName: '素材库',
            url: '/Admin/XncfModule/Start?uid=media',
            children: [{
                id: 'document-management',
                menuName: '文档管理',
                url: '',
                children: [{
                    id: 'duplicate-module-label',
                    menuName: '素材库',
                    url: '',
                    children: [{
                        id: 'media-home',
                        menuName: '首页',
                        url: url,
                        children: []
                    }]
                }]
            }]
        }
    ], shellHref);

    assert.equal(applied.activeTab.title, '首页');
    assert.deepEqual(applied.activeTab.menuPath, ['素材库', '文档管理']);

    const restored = initial({
        storedTabs: [{
            url: url,
            title: '首页',
            moduleName: '素材库',
            moduleUid: 'media',
            menuPath: applied.activeTab.menuPath
        }],
        openUrl: url
    });
    assert.deepEqual(restored.tabs.find(function (tab) { return !tab.isShell; }).menuPath,
        ['素材库', '文档管理']);
});

test('XNCF 标签路径省略扩展模块容器并保留公众号层级', function () {
    const url = '/Admin/WeixinManager/Archive?uid=weixin';
    const state = tabs.openTab(initial(), url, '统一用户档案', null, 20, shellHref).state;
    const applied = tabs.applyMenuTitles(state, [{
        id: 'weixin-module',
        menuName: '微信管理',
        moduleName: '微信管理',
        url: '/Admin/XncfModule/Start?uid=weixin',
        children: [{
            id: 'built-in-menu-2',
            menuName: '扩展模块',
            url: '',
            children: [{
                id: 'weixin-platform-hub',
                menuName: '微信平台中心',
                url: '',
                children: [{
                    id: 'official-accounts',
                    menuName: '公众号',
                    url: '',
                    children: [{
                        id: 'user-archive',
                        menuName: '统一用户档案',
                        url: url,
                        children: []
                    }]
                }]
            }]
        }]
    }], shellHref);

    assert.deepEqual(applied.activeTab.menuPath, ['微信管理', '微信平台中心', '公众号']);
});

test('XNCF 标签会携带模块名称、注册页面和稳定的 UID 颜色', function () {
    const state = tabs.openTab(initial(), '/Admin/Sandbox/Index?uid=sandbox', 'Sandbox panel', null, 20, shellHref).state;
    const applied = tabs.applyMenuTitles(state, [
        {
            id: 'module-sandbox',
            menuName: 'Sandbox',
            url: '/Admin/XncfModule/Start?uid=sandbox',
            children: [
                { id: 'sandbox-setup', menuName: 'Settings / Execute', url: '/Admin/XncfModule/Start?uid=sandbox', children: [] },
                { id: 'sandbox-home', menuName: 'Sandbox panel', url: '/Admin/Sandbox/Index?uid=sandbox', children: [] },
                { id: 'sandbox-setup-page', menuName: 'Environment setup', url: '/Admin/Sandbox/Setup?uid=sandbox', children: [] }
            ]
        }
    ], shellHref);
    const tab = applied.activeTab;
    assert.equal(tab.moduleName, 'Sandbox');
    assert.equal(tab.moduleUid, 'sandbox');
    assert.equal(tab.moduleLinks.length, 3);
    assert.equal(tab.moduleLinks.some(function (link) { return link.title === 'Environment setup'; }), true);
    assert.equal(tab.accentColor, tabs.accentColorFromUid('sandbox'));
    assert.equal(tab.accentColor, moduleColor.fromUid('sandbox'));
});

test('iframe Element 通知会转发到顶层 Shell', function () {
    const delivered = [];
    const parent = {
        ncfShowAdminMessage(options) {
            delivered.push(options);
            return 'forwarded';
        }
    };
    parent.parent = parent;
    const child = { parent };
    const fallback = () => assert.fail('不应回退到 iframe 内通知');
    fallback.success = () => assert.fail('不应回退到 iframe 内通知');
    const forward = tabs.createNotificationForwarder(child, fallback, 'ncfShowAdminMessage');

    assert.equal(forward.success('策略已保存'), 'forwarded');
    assert.deepEqual(delivered, [{ message: '策略已保存', type: 'success' }]);
});

test('独立页面通知在没有 Shell 时保持原行为', function () {
    const received = [];
    const standalone = {};
    standalone.parent = standalone;
    const fallback = options => {
        received.push(options);
        return 'local';
    };
    const forward = tabs.createNotificationForwarder(standalone, fallback, 'ncfShowAdminMessage');

    assert.equal(forward({ message: '本地提醒' }), 'local');
    assert.deepEqual(received, [{ message: '本地提醒' }]);
});

test('侧栏与顶部标签使用相同的模块 UID 色板', function () {
    const uid = 'sandbox';
    assert.equal(tabs.accentColorFromUid(uid), moduleColor.fromUid(uid));
    assert.equal(tabs.accentColorFromUid(''), '#c0c4cc');
});

test('相同 UID 始终使用相同模块色，不同 UID 可落入不同色板颜色', function () {
    const prefix = '11111111-2222-3333-4444-';
    const first = moduleColor.fromUid(prefix + '000000000001');
    const second = moduleColor.fromUid(prefix + 'ffffffffffff');
    assert.equal(first, moduleColor.fromUid(prefix + '000000000001'));
    assert.notEqual(first, second);
});

test('刷新后保留 XNCF 标签的模块上下文和 accent 色', function () {
    const restored = initial({
        storedTabs: [{
            url: '/Admin/Sandbox/Index?uid=sandbox',
            title: 'Sandbox panel',
            moduleName: 'Sandbox',
            moduleUid: 'sandbox',
            moduleLinks: [
                { id: 'sandbox-home', title: 'Sandbox panel', url: '/Admin/Sandbox/Index?uid=sandbox' }
            ],
            accentColor: tabs.accentColorFromUid('sandbox')
        }],
        openUrl: '/Admin/Sandbox/Index?uid=sandbox'
    });
    const tab = restored.tabs.find(function (item) { return !item.isShell; });
    assert.equal(tab.moduleName, 'Sandbox');
    assert.equal(tab.moduleUid, 'sandbox');
    assert.equal(tab.moduleLinks.length, 1);
    assert.equal(tab.accentColor, tabs.accentColorFromUid('sandbox'));
});

test('直接链接保留明确标题，加载后可替换；菜单标题默认保持优先', function () {
    let state = initial();
    state = tabs.openTab(state, '/Admin/NeuCharWorkflow/Index?uid=workflow', 'Go to NeuChar Workflow home', null, 20, shellHref).state;
    let tab = state.tabs.find(function (item) { return !item.isShell; });
    assert.equal(tab.title, 'Go to NeuChar Workflow home');
    const titled = tabs.updateTabPageTitle(state, tab.id, 'NeuChar Workflow');
    assert.equal(titled.changed, true);
    assert.equal(titled.tab.title, 'NeuChar Workflow');

    state = tabs.openTab(state, '/Admin/PromptRange/Prompt?uid=prompt', 'Prompt page', 42, 30, shellHref).state;
    tab = state.tabs.find(function (item) { return item.id === '/admin/promptrange/prompt?uid=prompt'; });
    const menuTitled = tabs.updateTabPageTitle(state, tab.id, 'PromptRange Prompt');
    assert.equal(menuTitled.changed, false);
    assert.equal(menuTitled.tab.title, 'Prompt page');
});

test('页面可主动覆盖菜单标题以展示当前业务对象', function () {
    const state = tabs.openTab(
        initial(),
        '/Admin/NeuCharWorkflow/Index?uid=workflow',
        'Workflow',
        42,
        20,
        shellHref).state;
    const tab = state.tabs.find(function (item) { return !item.isShell; });
    const titled = tabs.updateTabPageTitle(state, tab.id, 'Workflow · 发布审批', true);
    assert.equal(titled.changed, true);
    assert.equal(titled.tab.title, 'Workflow · 发布审批');
    assert.equal(titled.tab.titleSource, 'page');
});

test('新标签记录来源标签，并可以返回来源', function () {
    let state = initial();
    state = tabs.openTab(state, '/Admin/SystemConfig/Index', 'System configuration', 11, 20, shellHref).state;
    state = tabs.openTab(state, '/Admin/NeuCharWorkflow/Index?uid=workflow', 'Workflow home', null, 30, shellHref).state;
    const current = state.tabs.find(function (item) { return item.id === '/admin/neucharworkflow/index?uid=workflow'; });
    assert.equal(current.sourceTabId, '/admin/systemconfig/index');
    assert.equal(current.sourceTabTitle, 'System configuration');
    const returned = tabs.returnToSource(state, current.id, shellHref);
    assert.equal(returned.handled, true);
    assert.equal(returned.state.activeId, '/admin/systemconfig/index');
});

test('从模块标签打开新页面时保留模块浮窗上下文和 UID 颜色', function () {
    let state = initial();
    state = tabs.openTab(state, '/Admin/XncfModule/Start?uid=sandbox', 'Settings / Execute', 11, 20, shellHref).state;
    state = tabs.applyMenuTitles(state, [
        {
            id: 'module-sandbox',
            menuName: 'Sandbox',
            url: '/Admin/XncfModule/Start?uid=sandbox',
            children: [
                { id: 'sandbox-setup', menuName: 'Settings / Execute', url: '/Admin/XncfModule/Start?uid=sandbox', children: [] }
            ]
        }
    ], shellHref).state;

    const opened = tabs.openTab(
        state,
        '/Admin/NeuCharPivot/Access?moduleUid=sandbox',
        'NeuCharPivot - Access control',
        null,
        30,
        shellHref);
    const tab = opened.tab;
    assert.equal(tab.moduleName, 'Sandbox');
    assert.equal(tab.moduleUid, 'sandbox');
    assert.equal(tab.moduleLinks.length, 1);
    assert.equal(tab.accentColor, tabs.accentColorFromUid('sandbox'));
});

test('标签超出可视宽度时才显示左右滚动', function () {
    assert.deepEqual(tabs.tabScrollState(0, 200, 200), { canScrollLeft: false, canScrollRight: false });
    assert.deepEqual(tabs.tabScrollState(0, 480, 200), { canScrollLeft: false, canScrollRight: true });
    assert.deepEqual(tabs.tabScrollState(120, 480, 200), { canScrollLeft: true, canScrollRight: true });
    assert.deepEqual(tabs.tabScrollState(280, 480, 200), { canScrollLeft: true, canScrollRight: false });
});

test('当前页面写进外壳锚点，复制后能打开同一页', function () {
    const state = tabs.openTab(initial(), '/Admin/Role/Index?id=8', '角色', 2, 30, shellHref).state;
    const active = state.tabs.find(function (tab) { return tab.id === state.activeId; });
    const home = state.tabs.find(function (tab) { return tab.isShell; });
    assert.equal(tabs.shellAddress(active), '/Admin/Index?ncfShell=1#/Admin/Role/Index?id=8');
    assert.equal(tabs.shellAddress(home), '/Admin/Index?ncfShell=1');
    assert.equal(tabs.pageUrlFromLocationHash('#/Admin/Role/Index?id=8'), '/Admin/Role/Index?id=8');
    assert.equal(tabs.pageUrlFromLocationHash('#/Admin/NeuCharChat/Chat?mode=1#session-15'), '/Admin/NeuCharChat/Chat?mode=1#session-15');
    assert.equal(tabs.pageUrlFromLocationHash(''), '');
    assert.equal(tabs.pageUrlFromLocationHash('#session-15'), '');
    assert.equal(tabs.pageUrlFromLocationHash('#/Admin/Login'), '');
    assert.equal(tabs.pageUrlFromLocationHash('#/Admin/Login/Index'), '');

    const restored = initial({
        openUrl: tabs.pageUrlFromLocationHash('#/Admin/NeuCharChat/Chat?mode=1#session-15')
    });
    assert.equal(restored.activeId, '/admin/neucharchat/chat?mode=1');
    const chat = restored.tabs.find(function (tab) { return tab.id === restored.activeId; });
    assert.equal(chat.url, '/Admin/NeuCharChat/Chat?mode=1#session-15');
    assert.equal(chat.frameUrl.includes('#session-15'), true);
});

test('iframe 内部的查询和锚点写回外壳地址，并且仍是同一个标签', function () {
    const state = tabs.openTab(initial(), '/Admin/NeuCharChat/Chat', 'Admin Chat', 3, 20, shellHref).state;
    state.tabs.forEach(function (tab) {
        if (!tab.isShell) tab.loaded = true;
    });
    const chatBefore = state.tabs.find(function (tab) { return tab.id === '/admin/neucharchat/chat'; });
    const live = 'http://localhost:5080/Admin/NeuCharChat/Chat?embedded=1&ncfTab=1&sessionId=15&mode=1#session-15';
    const result = tabs.rememberTabAddress(state, live, live);
    assert.equal(result.changed, true);
    assert.equal(result.state.tabs.length, 2);
    assert.equal(result.tab.frameUrl, chatBefore.frameUrl);
    assert.equal(tabs.shellAddress(result.tab), '/Admin/Index?ncfShell=1#/Admin/NeuCharChat/Chat?mode=1&sessionId=15#session-15');
    assert.equal(tabs.rememberTabAddress(result.state, live, live).changed, false);
});

test('刷新时带会话锚点会回到原来的 AdminChat 标签', function () {
    const restored = initial({
        storedTabs: [{ url: '/Admin/NeuCharChat/Chat', title: 'Admin Chat', address: '/Admin/NeuCharChat/Chat' }],
        activeId: '/admin/neucharchat/chat',
        openUrl: '/Admin/NeuCharChat/Chat?mode=1&sessionId=15#session-15'
    });
    const chats = restored.tabs.filter(function (tab) { return !tab.isShell; });
    assert.equal(chats.length, 1);
    assert.equal(chats[0].id, '/admin/neucharchat/chat');
    assert.equal(restored.activeId, chats[0].id);
    assert.equal(chats[0].frameUrl.includes('sessionId=15'), true);
    assert.equal(chats[0].frameUrl.includes('#session-15'), true);
    assert.equal(chats[0].frameUrl.includes('embedded=1'), true);
    assert.equal(tabs.shellAddress(chats[0]), '/Admin/Index?ncfShell=1#/Admin/NeuCharChat/Chat?mode=1&sessionId=15#session-15');
});

test('Workflow 当前设计器地址刷新后仍恢复选中的工作流', function () {
    let state = tabs.openTab(
        initial(),
        '/Admin/NeuCharWorkflow/Index',
        'Workflow',
        42,
        20,
        shellHref).state;
    const live = 'http://localhost:5080/Admin/NeuCharWorkflow/Index?embedded=1&ncfTab=1&workflowId=27';
    const remembered = tabs.rememberTabAddress(state, live, live);
    assert.equal(remembered.changed, true);
    assert.equal(
        tabs.shellAddress(remembered.tab),
        '/Admin/Index?ncfShell=1#/Admin/NeuCharWorkflow/Index?workflowId=27');

    state = initial({
        storedTabs: remembered.state.tabs,
        activeId: remembered.tab.id,
        openUrl: '/Admin/NeuCharWorkflow/Index?workflowId=27'
    });
    const workflow = state.tabs.find(function (tab) { return !tab.isShell; });
    assert.equal(state.activeId, workflow.id);
    assert.equal(workflow.frameUrl.includes('workflowId=27'), true);
});

test('超出上限时关闭最早且不是当前、也不是首页的标签', function () {
    let state = initial();
    for (let i = 0; i < tabs.MAX_ADMIN_TABS + 2; i++) {
        state = tabs.openTab(state, '/Admin/Page/Item?id=' + i, '页面' + i, i, i + 1, shellHref).state;
    }
    assert.equal(state.tabs.length, tabs.MAX_ADMIN_TABS);
    assert.equal(state.tabs.some(function (tab) { return tab.isShell; }), true);
    assert.equal(state.activeId, '/admin/page/item?id=' + (tabs.MAX_ADMIN_TABS + 1));
    assert.equal(state.tabs.some(function (tab) { return tab.id === '/admin/page/item?id=0'; }), false);
});

test('switching tabs keeps previously loaded iframe pages mounted', function () {
    let state = initial();
    state = tabs.openTab(state, '/Admin/First/Index', 'First', 1, 20, shellHref).state;
    const firstId = state.activeId;
    state = tabs.openTab(state, '/Admin/Second/Index', 'Second', 2, 30, shellHref).state;

    assert.equal(state.tabs.find(function (tab) { return tab.id === firstId; }).loaded, true);
    assert.equal(state.tabs.find(function (tab) { return tab.id === state.activeId; }).loaded, true);
});
