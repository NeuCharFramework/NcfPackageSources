var NCF_ADMIN_NAV_STORAGE_KEYS = {
    openedMenus: 'ncf.admin.navMenu.openedMenus',
    scrollTop: 'ncf.admin.navMenu.scrollTop'
};

function getStoredNavMenuOpenedMenus() {
    try {
        var openedMenus = JSON.parse(window.sessionStorage.getItem(NCF_ADMIN_NAV_STORAGE_KEYS.openedMenus));
        return Array.isArray(openedMenus) ? openedMenus : [];
    } catch (e) {
        return [];
    }
}


function filterNavMenuTree(list, keyword) {
    if (!list || list.length === 0) {
        return [];
    }
    var kw = String(keyword || '').trim().toLowerCase();
    if (!kw) {
        return list;
    }
    var result = [];
    list.forEach(function (node) {
        var children = node.children || [];
        var selfMatched = String(node.menuName || '').toLowerCase().indexOf(kw) >= 0;
        var keptChildren = selfMatched ? children : filterNavMenuTree(children, kw);
        if (selfMatched || keptChildren.length > 0) {
            result.push(Object.assign({}, node, { children: keptChildren }));
        }
    });
    return result;
}


function collectNavMenuSubmenuIndexes(list) {
    var indexes = [];
    (list || []).forEach(function (node) {
        var children = node.children || [];
        if (children.length > 0) {
            indexes.push(node.index !== undefined && node.index !== null ? node.index : node.id);
            indexes = indexes.concat(collectNavMenuSubmenuIndexes(children));
        }
    });
    return indexes;
}

var Store = new Vuex.Store({
    state: {
        pageSrc: '1',
        resourceCodes: [],
        accountMenuVisible: false,
        adminTabs: {
            enabled: false,
            shellId: '',
            activeId: '',
            hoveredTabId: '',
            tabs: [],
            maximized: false,
            maximizedTabId: '',
            splitLeftId: '',
            splitRightId: '',
            splitPinnedId: '',
            splitRatio: 50,
            splitActive: false,
            splitGroups: [],
            contextMenu: {
                visible: false,
                x: 0,
                y: 0,
                tabId: ''
            },
            canScrollLeft: false,
            canScrollRight: false
        },
        navMenu: {
            navMenuList: [],
            searchKeyword: '',
            navigationPath: [],

            searchInputLocked: true,
            isCollapse:JSON.parse( window.sessionStorage.getItem('isCollapse'))|| false,
            openedMenus: getStoredNavMenuOpenedMenus(),
            variables: {
                menuBg: '#304156',
                menuText: '#bfcbd9',
                menuActiveText: '#409EFF'
            },

            activeMenu: window.sessionStorage.getItem('activeMenu') || '0'
        }
    },
    getters: {

        filteredNavMenuList: function (state) {
            return filterNavMenuTree(state.navMenu.navMenuList, state.navMenu.searchKeyword);
        },

        currentNavMenu: function (state, getters) {
            return window.NcfAdminNavMenu.childrenAtPath(
                getters.filteredNavMenuList,
                state.navMenu.navigationPath);
        },

        currentNavMenuItems: function (state, getters) {
            return getters.currentNavMenu.items;
        },

        currentNavMenuTitle: function (state, getters) {
            var nodes = getters.currentNavMenu.nodes;
            return nodes.length ? nodes[nodes.length - 1].menuName : '';
        },

        effectiveNavMenuOpeneds: function (state) {
            var keyword = String(state.navMenu.searchKeyword || '').trim();
            if (!keyword) {
                return state.navMenu.openedMenus;
            }
            var searched = collectNavMenuSubmenuIndexes(filterNavMenuTree(state.navMenu.navMenuList, keyword));

            return state.navMenu.openedMenus.concat(
                searched.filter(function (index) {
                    return state.navMenu.openedMenus.indexOf(index) < 0;
                })
            );
        },
        isNavMenuSearching: function (state) {
            return String(state.navMenu.searchKeyword || '').trim().length > 0;
        },


        adminIframeTabs: function (state) {
            if (!state.adminTabs || !state.adminTabs.enabled) {
                return [];
            }
            return state.adminTabs.tabs.filter(function (tab) {
                return !tab.isShell && tab.loaded;
            });
        },
        adminPinnedTabs: function (state) {
            if (!state.adminTabs || !state.adminTabs.enabled) {
                return [];
            }
            var splitHasPinnedTab = state.adminTabs.tabs.some(function (tab) {
                return (tab.id === state.adminTabs.splitLeftId || tab.id === state.adminTabs.splitRightId)
                    && tab.pinned;
            });
            return state.adminTabs.tabs.filter(function (tab) {
                var isSplitMember = tab.id === state.adminTabs.splitLeftId || tab.id === state.adminTabs.splitRightId;
                return !tab.isShell && (tab.pinned || (splitHasPinnedTab && isSplitMember));
            });
        },
        adminScrollableTabs: function (state) {
            if (!state.adminTabs || !state.adminTabs.enabled) {
                return [];
            }
            var splitHasPinnedTab = state.adminTabs.tabs.some(function (tab) {
                return (tab.id === state.adminTabs.splitLeftId || tab.id === state.adminTabs.splitRightId)
                    && tab.pinned;
            });
            return state.adminTabs.tabs.filter(function (tab) {
                var isSplitMember = tab.id === state.adminTabs.splitLeftId || tab.id === state.adminTabs.splitRightId;
                return !tab.pinned && !(splitHasPinnedTab && isSplitMember);
            });
        },
        adminTabContextTab: function (state) {
            if (!state.adminTabs || !state.adminTabs.contextMenu) {
                return null;
            }
            return state.adminTabs.tabs.find(function (tab) {
                return tab.id === state.adminTabs.contextMenu.tabId;
            }) || null;
        },
        adminTabContextInSplit: function (state) {
            var tabId = state.adminTabs.contextMenu.tabId;
            return state.adminTabs.splitGroups.some(function (group) {
                return group.leftId === tabId || group.rightId === tabId;
            });
        },
        adminTabContextSplitGroup: function (state) {
            var tabId = state.adminTabs.contextMenu.tabId;
            return state.adminTabs.splitGroups.find(function (group) {
                return group.leftId === tabId || group.rightId === tabId;
            }) || null;
        },
        navMenuRenderKey: function (state) {
            var keyword = String(state.navMenu.searchKeyword || '').trim();
            var pathSuffix = '-path-' + state.navMenu.navigationPath.join('|');
            if (!keyword) {
                return 'nav-menu-normal' + pathSuffix;
            }
            return 'nav-menu-searching-' + collectNavMenuSubmenuIndexes(
                filterNavMenuTree(state.navMenu.navMenuList, keyword)).join('|')
                + pathSuffix;
        }
    },
    mutations: {
        changePageSrc(state, data) {
            state.pageSrc = data;
        },
        saveResourceCodes(state, data) {
            state.resourceCodes = data;
        },

        setAccountMenuVisible(state, data) {
            state.accountMenuVisible = data;
        },

        changeIsCollapse(state,data) {
            state.navMenu.isCollapse = data;
        },

        changeOpenedMenus(state, data) {
            state.navMenu.openedMenus = data;
        },

        savenavMenuList(state, data) {
            state.navMenu.navMenuList = data;
        },

        setNavigationPath(state, data) {
            state.navMenu.navigationPath = Array.isArray(data) ? data.slice() : [];
        },

        setNavMenuSearchKeyword(state, data) {
            state.navMenu.searchKeyword = data || '';
        },

        unlockNavMenuSearch(state) {
            state.navMenu.searchInputLocked = false;
        }
    }
});
