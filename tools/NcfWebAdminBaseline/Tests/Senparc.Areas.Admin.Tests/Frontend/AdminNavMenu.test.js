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
    assert.deepEqual(result.navigationPath, []);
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
    assert.deepEqual(result.navigationPath, ['weixin', 'mp']);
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

test('XNCF module roots remain dropdown menus before an explicit drill-down', function () {
    const menu = [{
        id: 'module',
        isXncfModule: true,
        children: [{ id: 'group', children: [{ id: 'page', children: [] }] }]
    }];
    const result = navMenu.navigationForTarget(menu, 'group', '');
    assert.deepEqual(result.navigationPath, ['module', 'group']);
    assert.equal(menu[0].isXncfModule, true);
});
