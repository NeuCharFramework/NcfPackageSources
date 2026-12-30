const assert = require('node:assert/strict');
const test = require('node:test');
const navMenu = require('../../../Senparc.Areas.Admin/wwwroot/js/Admin/Shared/AdminNavMenu.js');

test('legacy flat area menus resolve without a navigation drill-down', function () {
    const menu = [
        {
            id: 'module',
            children: [
                { id: 'home', index: 'home', menuName: 'Home', url: '/Admin/Module/Index', children: [] }
            ]
        }
    ];
    const result = navMenu.navigationForTarget(menu, 'home', '/Admin/Module/Index');
    assert.deepEqual(result.navigationPath, ['module']);
    assert.deepEqual(result.openedMenus, ['module']);
    assert.equal(result.targetId, 'home');
});

test('nested XNCF menus resolve every focused level and keep the parent menu open', function () {
    const menu = [
        {
            id: 'extensions',
            children: [
                {
                    id: 'weixin',
                    isXncfModule: true,
                    children: [
                        {
                            id: 'mp',
                            children: [
                                { id: 'accounts', index: 'accounts', menuName: 'Accounts', url: '/Admin/Weixin/Mp/Accounts', children: [] }
                            ]
                        }
                    ]
                }
            ]
        }
    ];
    const result = navMenu.navigationForTarget(menu, 'accounts', '/Admin/Weixin/Mp/Accounts');
    assert.deepEqual(result.navigationPath, ['extensions', 'weixin', 'mp']);
    assert.deepEqual(result.openedMenus, ['extensions']);
    assert.deepEqual(result.menuPath.map(navMenu.nodeId), ['extensions', 'weixin', 'mp', 'accounts']);
});

test('childrenAtPath returns the current recursive menu level', function () {
    const menu = [{
        id: 'module',
        children: [{ id: 'group', children: [{ id: 'page', children: [] }] }]
    }];
    const result = navMenu.childrenAtPath(menu, ['module', 'group']);
    assert.deepEqual(result.nodes.map(navMenu.nodeId), ['module', 'group']);
    assert.deepEqual(result.items.map(navMenu.nodeId), ['page']);
});

test('generated menu IDs can change while URL keeps the active tab on its level', function () {
    const menu = [{
        id: 'published-module',
        isXncfModule: true,
        children: [{ id: 'page', url: '/Admin/Module/Page?uid=module', children: [] }]
    }];
    const result = navMenu.navigationForTarget(
        menu,
        'old-generated-id',
        '/Admin/Module/Page/?embedded=1&ncfTab=1&uid=module#session-15');
    assert.deepEqual(result.navigationPath, ['published-module']);
    assert.equal(result.targetId, 'page');
});

test('clicking a directory includes that directory in the visible path', function () {
    const menu = [{
        id: 'extensions',
        children: [{
            id: 'module',
            isXncfModule: true,
            children: [{ id: 'group', children: [{ id: 'page', children: [] }] }]
        }]
    }];
    const path = navMenu.findMenuPath(menu, 'group', '');
    assert.deepEqual(navMenu.navigationPathForMenuPath(path), ['extensions', 'module', 'group']);
});

test('an XNCF module exposes its child directory as an enterable level', function () {
    const menu = [{
        id: 'extensions',
        children: [{
            id: 'weixin',
            isXncfModule: true,
            children: [{
                id: 'content',
                children: [{ id: 'article', children: [] }]
            }, {
                id: 'users',
                children: [{ id: 'user', children: [] }]
            }]
        }]
    }];
    const contentPath = navMenu.findMenuPath(menu, 'content', '');
    const usersPath = navMenu.findMenuPath(menu, 'users', '');
    assert.deepEqual(navMenu.navigationPathForMenuPath(contentPath), ['extensions', 'weixin', 'content']);
    assert.deepEqual(navMenu.navigationPathForMenuPath(usersPath), ['extensions', 'weixin', 'users']);
});

test('invalid navigation paths do not render the root menu as a deeper level', function () {
    const result = navMenu.childrenAtPath([{ id: 'root', children: [] }], ['missing']);
    assert.deepEqual(result.items, []);
    assert.equal(result.valid, false);
});
