
Vue.prototype.toggleSideBar = function () {
    Store.commit('changeIsCollapse', !Store.state.navMenu.isCollapse);
    let isCollapse = JSON.parse(window.sessionStorage.getItem('isCollapse')) || false;

    window.sessionStorage.setItem('isCollapse', !isCollapse);
};

Vue.prototype.ncfAdminNavBackLabel = (window.NCF_ADMIN_TABS_TEXT || {}).backMenu || '返回上级菜单';
Vue.prototype.ncfAdminNavEnterLabel = (window.NCF_ADMIN_TABS_TEXT || {}).enterMenu || '进入下级菜单';


Vue.prototype.menuSelect = function (key, keypath) {
    if (document.body.classList.contains('ncf-admin-embedded')) {
        return;
    }
    window.sessionStorage.setItem('activeMenu', key);

    saveOpenedMenus((keypath || []).slice(0, -1), true);
};


Vue.prototype.menuOpen = function (key, keypath) {
    saveOpenedMenus(keypath || [key], true);
};


Vue.prototype.menuClose = function (key) {
    saveOpenedMenus([key], false);
};

Vue.prototype.leaveNavMenu = function () {
    var path = Store.state.navMenu.navigationPath.slice();
    if (!path.length) {
        return;
    }
    path.pop();
    Store.commit('setNavigationPath', path);
};

Vue.prototype.goNavMenuLevel = function (level) {
    var requestedLevel = Number(level);
    var path = Store.state.navMenu.navigationPath.slice();
    if (!Number.isInteger(requestedLevel) || requestedLevel < 0 || requestedLevel >= path.length) {
        return;
    }
    Store.commit('setNavigationPath', path.slice(0, requestedLevel + 1));
};

function currentAdminTab() {
    var tabs = Store.state.adminTabs && Store.state.adminTabs.tabs || [];
    return tabs.find(function (tab) {
        return tab.id === Store.state.adminTabs.activeId;
    }) || null;
}

function openNavMenuAncestors(indexes) {
    if (!indexes || !indexes.length) {
        return;
    }
    Vue.nextTick(function () {
        var menus = document.querySelectorAll('.el-aside-index .el-menu');
        for (var i = 0; i < menus.length; i += 1) {
            var menu = menus[i].__vue__;
            if (!menu || typeof menu.open !== 'function') {
                continue;
            }
            indexes.forEach(function (index) {
                var key = String(index);
                if (menu.items && Object.prototype.hasOwnProperty.call(menu.items, key)) {
                    menu.open(key);
                }
            });
            break;
        }
    });
}

function findRenderedMenuItem(index) {
    if (index === undefined || index === null || index === '') {
        return null;
    }
    var key = String(index);
    var items = document.querySelectorAll('.el-aside-index [data-menu-index]');
    for (var i = 0; i < items.length; i += 1) {
        if (items[i].getAttribute('data-menu-index') === key) {
            return items[i].classList.contains('el-menu-item')
                ? items[i]
                : items[i].querySelector('.el-submenu__title');
        }
    }
    return null;
}

function isRenderedMenuItemVisible(index) {
    var target = findRenderedMenuItem(index);
    if (!target || typeof target.getBoundingClientRect !== 'function') {
        return false;
    }
    var rect = target.getBoundingClientRect();
    return rect.width > 0 && rect.height > 0;
}

function scrollNavMenuItemIntoView(index) {
    Vue.nextTick(function () {
        var schedule = window.requestAnimationFrame || function (callback) {
            return window.setTimeout(callback, 0);
        };
        schedule(function () {
            var target = findRenderedMenuItem(index);
            var scrollWrap = document.querySelector('.el-aside-index .scrollbar-wrapper');
            if (!target || !scrollWrap) {
                return;
            }

            var targetRect = target.getBoundingClientRect();
            var wrapperRect = scrollWrap.getBoundingClientRect();
            var targetTop = scrollWrap.scrollTop
                + targetRect.top
                - wrapperRect.top
                - Math.max(0, (scrollWrap.clientHeight - targetRect.height) / 2);
            var maxTop = Math.max(0, scrollWrap.scrollHeight - scrollWrap.clientHeight);
            var nextTop = Math.min(maxTop, Math.max(0, targetTop));
            if (Math.abs(scrollWrap.scrollTop - nextTop) < 2) {
                return;
            }
            if (typeof scrollWrap.scrollTo === 'function') {
                scrollWrap.scrollTo({ top: nextTop, behavior: 'smooth' });
            } else {
                scrollWrap.scrollTop = nextTop;
            }
        });
    });
}

function stickyAncestorTitles(scrollWrap, stickyHeight) {
    var viewport = scrollWrap.getBoundingClientRect();
    var visibleTop = viewport.top + stickyHeight;
    var menuRow = null;
    var scanX = [
        viewport.left + Math.min(24, Math.max(0, scrollWrap.clientWidth - 1)),
        viewport.left + Math.min(72, Math.max(0, scrollWrap.clientWidth - 1)),
        viewport.left + Math.max(0, scrollWrap.clientWidth / 2)
    ];

    for (var y = visibleTop + 1; y < viewport.bottom && !menuRow; y += 4) {
        for (var xIndex = 0; xIndex < scanX.length && !menuRow; xIndex += 1) {
            var hit = document.elementFromPoint(scanX[xIndex], y);
            menuRow = hit && hit.closest
                ? hit.closest('.el-submenu__title, .el-menu-item')
                : null;
        }
    }

    var ancestors = [];
    var submenu = menuRow && menuRow.closest('.el-submenu');
    while (submenu && scrollWrap.contains(submenu)) {
        var title = null;
        for (var childIndex = 0; childIndex < submenu.children.length; childIndex += 1) {
            if (submenu.children[childIndex].classList.contains('el-submenu__title')) {
                title = submenu.children[childIndex];
                break;
            }
        }

        if (title && submenu.classList.contains('is-opened')) {
            var titleRect = title.getBoundingClientRect();
            var submenuRect = submenu.getBoundingClientRect();
            if (titleRect.top + titleRect.height * 0.8 <= viewport.top &&
                submenuRect.bottom > visibleTop) {
                ancestors.push(title);
            }
        }

        submenu = submenu.parentElement
            ? submenu.parentElement.closest('.el-submenu')
            : null;
    }

    return ancestors.reverse();
}

function updateStickyNavAncestors(scrollWrap) {
    var aside = scrollWrap.closest('.el-aside-index');
    if (!aside) {
        return;
    }

    var scrollbar = scrollWrap.parentElement;
    var overlayHost = scrollbar && scrollbar.classList.contains('el-scrollbar')
        ? scrollbar
        : aside;
    var overlay = overlayHost.querySelector('.admin-nav-sticky-ancestors');
    if (!overlay) {
        overlay = document.createElement('div');
        overlay.className = 'admin-nav-sticky-ancestors';
        overlay.setAttribute('aria-hidden', 'true');
        overlayHost.appendChild(overlay);
    }

    var viewport = scrollWrap.getBoundingClientRect();
    var hostRect = overlayHost.getBoundingClientRect();
    overlay.style.top = (viewport.top - hostRect.top) + 'px';
    overlay.style.left = (viewport.left - hostRect.left) + 'px';
    overlay.style.width = Math.max(0, Math.min(
        scrollWrap.clientWidth,
        hostRect.right - viewport.left)) + 'px';

    var stickyHeight = overlay.offsetHeight;
    if (stickyHeight <= 0) {
        var firstTitle = scrollWrap.querySelector('.el-submenu__title');
        stickyHeight = firstTitle ? firstTitle.getBoundingClientRect().height : 44;
    }

    var ancestors = [];
    var signature = '';
    var seenSignatures = Object.create(null);
    for (var pass = 0; pass <= scrollWrap.querySelectorAll('.el-submenu').length; pass += 1) {
        ancestors = stickyAncestorTitles(scrollWrap, stickyHeight);
        signature = ancestors.map(function (title) {
            return [
                title.parentElement.getAttribute('data-menu-index') || '',
                title.textContent.trim(),
                Math.round(title.getBoundingClientRect().height)
            ].join(':');
        }).join('|');

        if (seenSignatures[signature]) {
            break;
        }
        seenSignatures[signature] = true;

        var nextStickyHeight = ancestors.reduce(function (height, title) {
            var titleRect = title.getBoundingClientRect();
            var computedStyle = window.getComputedStyle(title);
            return height
                + titleRect.height
                + (parseFloat(computedStyle.marginTop) || 0)
                + (parseFloat(computedStyle.marginBottom) || 0);
        }, 0);
        if (Math.abs(nextStickyHeight - stickyHeight) < 1) {
            break;
        }
        stickyHeight = nextStickyHeight;
    }

    if (overlay._ncfNavStickySignature !== signature) {
        overlay.textContent = '';
        ancestors.forEach(function (sourceTitle) {
            var sourceSubmenu = sourceTitle.parentElement;
            var sourceRect = sourceTitle.getBoundingClientRect();
            var computedStyle = window.getComputedStyle(sourceTitle);
            var row = document.createElement('div');
            var clone = sourceTitle.cloneNode(true);
            row.className = 'admin-nav-sticky-ancestor';
            row.style.height = (sourceRect.height
                + (parseFloat(computedStyle.marginTop) || 0)
                + (parseFloat(computedStyle.marginBottom) || 0)) + 'px';

            if (sourceSubmenu.classList.contains('admin-nav-xncf-module')) {
                row.classList.add('admin-nav-xncf-module');
                var moduleColor = window.getComputedStyle(sourceSubmenu)
                    .getPropertyValue('--admin-nav-xncf-color');
                if (moduleColor) {
                    row.style.setProperty('--admin-nav-xncf-color', moduleColor);
                }
            }

            clone.removeAttribute('data-menu-index');
            clone.style.margin = '0';
            clone.style.height = sourceRect.height + 'px';
            var arrow = clone.querySelector('.el-submenu__icon-arrow');
            if (arrow) {
                arrow.remove();
            }
            var actions = clone.querySelector('.admin-nav-submenu-actions');
            if (actions) {
                actions.remove();
            }

            row.appendChild(clone);
            overlay.appendChild(row);
        });
        overlay._ncfNavStickySignature = signature;
    }

    overlay.style.display = ancestors.length ? 'flex' : 'none';
}

function scheduleStickyNavAncestors(scrollWrap) {
    if (scrollWrap._ncfNavStickyUpdateScheduled) {
        return;
    }
    scrollWrap._ncfNavStickyUpdateScheduled = true;
    var schedule = window.requestAnimationFrame || function (callback) {
        return window.setTimeout(callback, 0);
    };
    schedule(function () {
        scrollWrap._ncfNavStickyUpdateScheduled = false;
        updateStickyNavAncestors(scrollWrap);
    });
}

window.ncfEnterAdminMenu = function (menuId) {
    var id = String(menuId === undefined || menuId === null ? '' : menuId);
    if (!id) {
        return;
    }
    var menuPath = window.NcfAdminNavMenu.findMenuPath(
        Store.state.navMenu.navMenuList,
        id,
        '');
    if (menuPath.length) {
        Store.commit(
            'setNavigationPath',
            window.NcfAdminNavMenu.navigationPathForMenuPath(menuPath));
    }
};

window.ncfSyncAdminMenuSelection = function (menuIndex, menuUrl) {
    var menuList = Store.state.navMenu.navMenuList;
    if (!Array.isArray(menuList) || !menuList.length) {
        return;
    }

    var tab = currentAdminTab();
    var targetIndex = menuIndex || (tab && tab.menuIndex);
    var targetUrl = menuUrl || (tab && (tab.address || tab.url));
    if (!targetIndex && !targetUrl) {
        Store.commit('setNavigationPath', []);
        return;
    }

    var navigation = window.NcfAdminNavMenu.navigationForTarget(menuList, targetIndex, targetUrl);
    if (!navigation.menuPath.length) {
        return;
    }

    var targetNode = navigation.menuPath[navigation.menuPath.length - 1];
    var targetIsLeaf = !(targetNode.children && targetNode.children.length);
    if (targetIsLeaf && isRenderedMenuItemVisible(navigation.targetId)) {
        // Clicking a visible page must not unexpectedly replace the expanded
        // XNCF menu with a deeper level. Deep navigation is only for folders.
        scrollNavMenuItemIntoView(navigation.targetId);
        return;
    }

    Store.commit('setNavigationPath', navigation.navigationPath);
    saveOpenedMenus(navigation.openedMenus, true);
    openNavMenuAncestors(navigation.openedMenus);
    scrollNavMenuItemIntoView(navigation.targetId);
};

window.addEventListener('ncf-admin-tabs-changed', function (event) {
    var state = event && event.detail;
    var active = state && state.tabs && state.tabs.find(function (tab) {
        return tab.id === state.activeId;
    });
    if (active) {
        window.ncfSyncAdminMenuSelection(active.menuIndex, active.address || active.url);
    }
});

function saveOpenedMenus(menuIndexes, isOpened) {
    var openedMenus = Store.state.navMenu.openedMenus.slice();

    (menuIndexes || []).forEach(function (menuIndex) {
        var position = openedMenus.indexOf(menuIndex);
        if (isOpened && position < 0) {
            openedMenus.push(menuIndex);
        } else if (!isOpened && position >= 0) {
            openedMenus.splice(position, 1);
        }
    });

    Store.commit('changeOpenedMenus', openedMenus);
    try {
        window.sessionStorage.setItem(NCF_ADMIN_NAV_STORAGE_KEYS.openedMenus, JSON.stringify(openedMenus));
    } catch (e) {

    }
}

function restoreNavMenuScroll() {
    var scrollWrap = document.querySelector('.el-aside-index .scrollbar-wrapper');
    if (!scrollWrap) {
        return;
    }

    var storedScrollTop = 0;
    try {
        storedScrollTop = Number(window.sessionStorage.getItem(NCF_ADMIN_NAV_STORAGE_KEYS.scrollTop));
    } catch (e) {
        storedScrollTop = 0;
    }

    if (Number.isFinite(storedScrollTop) && storedScrollTop > 0) {
        scrollWrap.scrollTop = storedScrollTop;
    }

    if (scrollWrap._ncfNavScrollPersistenceBound) {
        return;
    }

    var saveScrollTop = function () {
        try {
            window.sessionStorage.setItem(NCF_ADMIN_NAV_STORAGE_KEYS.scrollTop, String(scrollWrap.scrollTop));
        } catch (e) {

        }
        scheduleStickyNavAncestors(scrollWrap);
    };

    scrollWrap.addEventListener('scroll', saveScrollTop, { passive: true });
    window.addEventListener('pagehide', saveScrollTop);
    window.addEventListener('resize', function () {
        scheduleStickyNavAncestors(scrollWrap);
    });
    if (typeof MutationObserver !== 'undefined') {
        scrollWrap._ncfNavStickyObserver = new MutationObserver(function () {
            scheduleStickyNavAncestors(scrollWrap);
        });
        scrollWrap._ncfNavStickyObserver.observe(scrollWrap, {
            attributes: true,
            childList: true,
            subtree: true,
            attributeFilter: ['class', 'style']
        });
    }
    scheduleStickyNavAncestors(scrollWrap);
    scrollWrap._ncfNavScrollPersistenceBound = true;
}


var navMenuRequest = null;

function isEmbeddedAdminDocument() {
    if (window.top !== window) {
        return true;
    }

    var body = document.body;
    if (body && body.classList.contains('ncf-admin-embedded')) {
        return true;
    }

    var params = new URLSearchParams(window.location.search || '');
    return params.get('embedded') === '1' || params.get('ncfTab') === '1';
}

function copyParentNavMenu() {
    if (!isEmbeddedAdminDocument() || window.top === window) {
        return false;
    }

    try {
        var parentStore = window.top.Store;
        var parentNavMenu = parentStore
            && parentStore.state
            && parentStore.state.navMenu
            && parentStore.state.navMenu.navMenuList;
        if (!Array.isArray(parentNavMenu) || parentNavMenu.length === 0) {
            return false;
        }

        Store.commit('savenavMenuList', parentNavMenu);
        return true;
    } catch (error) {
        console.debug('[NCF][AdminNav] Unable to reuse the parent menu', error && error.message);
        return false;
    }
}

function getNavMenu() {
    if (isEmbeddedAdminDocument()) {
        copyParentNavMenu();
        return Promise.resolve();
    }

    if (navMenuRequest) {
        return navMenuRequest;
    }

    navMenuRequest = service.get("/Admin/index?handler=MenuResource").then(res => {
        if (res.data.success) {
            var temp = res.data.data.menuList;
            myfunctionMain(temp);

            Store.commit('savenavMenuList', temp);

            Vue.nextTick(function () {
                if (typeof window.ncfSyncAdminTabsWithMenu === 'function') {
                    window.ncfSyncAdminTabsWithMenu(temp);
                }
                if (window.requestAnimationFrame) {
                    window.requestAnimationFrame(restoreNavMenuScroll);
                } else {
                    window.setTimeout(restoreNavMenuScroll, 0);
                }
            });

            window.sessionStorage.setItem('saveResourceCodes', JSON.stringify(res.data.data.resourceCodes));
            return;
        }
        throw new Error('Failed to refresh the administrator menu.');
    }).finally(function () {
        navMenuRequest = null;
    });

    return navMenuRequest;
}

window.ncfRefreshAdminMenu = function () {
    if (window.top !== window && typeof window.top.ncfRefreshAdminMenu === 'function') {
        return window.top.ncfRefreshAdminMenu();
    }
    return getNavMenu();
};

getNavMenu().catch(function (error) {
    console.error('Failed to load the administrator menu:', error);
});




var ncfNavSearchAutocompleteToken = 'ncf-nav-search-' + Math.random().toString(36).slice(2);
Vue.prototype.ncfNavSearchAutocomplete = ncfNavSearchAutocompleteToken;

Vue.prototype.unlockNavMenuSearch = function (event) {
    var target = event && event.target;
    var root = target && target.closest ? target.closest('.admin-nav-search') : document.querySelector('.admin-nav-search');
    var input = root ? root.querySelector('.el-input__inner') : null;
    if (input) {
        input.readOnly = false;
        input.removeAttribute('name');
    }
    if (Store.state.navMenu.searchInputLocked) {
        Store.commit('unlockNavMenuSearch');
    }
};

function isNavMenuSearchInput(target) {
    return !!(target && target.closest && target.classList && target.classList.contains('el-input__inner') && target.closest('.admin-nav-search'));
}

function markNavMenuSearchUserEdited(input) {
    input._ncfUserEdited = true;
}

function logNavMenuSearchAutofill(input, message) {
    if (!input || input._ncfAutofillLogged || !window.console || !console.debug) {
        return;
    }
    input._ncfAutofillLogged = true;
    console.debug(message);
}

function clearNavMenuSearchAutofill(input) {
    if (!input || input._ncfUserEdited) {
        return;
    }
    input.removeAttribute('name');
    if (!String(Store.state.navMenu.searchKeyword || '') && input.value) {
        input.value = '';
        logNavMenuSearchAutofill(input, '[NCF] 已忽略菜单搜索框的浏览器自动填充');
    }
}


document.addEventListener('keydown', function (event) {
    if (isNavMenuSearchInput(event.target)) {
        markNavMenuSearchUserEdited(event.target);
    }
}, true);
document.addEventListener('paste', function (event) {
    if (isNavMenuSearchInput(event.target)) {
        markNavMenuSearchUserEdited(event.target);
    }
}, true);
document.addEventListener('drop', function (event) {
    if (isNavMenuSearchInput(event.target)) {
        markNavMenuSearchUserEdited(event.target);
    }
}, true);
document.addEventListener('input', function (event) {
    var input = event.target;
    if (!isNavMenuSearchInput(input) || input._ncfUserEdited) {
        return;
    }
    event.stopImmediatePropagation();
    input.value = '';
    logNavMenuSearchAutofill(input, '[NCF] 已拦截菜单搜索框的浏览器自动填充');
}, true);
document.addEventListener('animationstart', function (event) {
    if (event.animationName === 'ncf-nav-search-autofill-start') {
        clearNavMenuSearchAutofill(event.target);
    }
}, true);

function bindNavMenuSearchInput(input) {
    if (!input || input._ncfNavSearchGuardBound) {
        return;
    }
    input._ncfNavSearchGuardBound = true;
    input.removeAttribute('name');
    input.setAttribute('autocomplete', ncfNavSearchAutocompleteToken);
}

function watchNavMenuSearchAutofill() {
    var ticks = 0;
    var observed = false;

    var scan = function () {
        var inputs = document.querySelectorAll('.admin-nav-search .el-input__inner');
        for (var i = 0; i < inputs.length; i++) {
            bindNavMenuSearchInput(inputs[i]);
            clearNavMenuSearchAutofill(inputs[i]);
        }
        if (!observed && inputs.length && window.MutationObserver) {
            var box = document.querySelector('.admin-nav-search');
            if (box) {
                observed = true;
                var observer = new MutationObserver(function () {
                    scan();
                });
                observer.observe(box, {
                    subtree: true,
                    childList: true,
                    attributes: true,
                    attributeFilter: ['name', 'value']
                });
            }
        }
    };

    var start = function () {
        scan();

        var timer = window.setInterval(function () {
            scan();
            ticks++;
            if (ticks >= 40) {
                window.clearInterval(timer);
            }
        }, 250);
    };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', start);
    } else {
        start();
    }
}

watchNavMenuSearchAutofill();


function myfunctionMain(list) {
    if (!list || list.length === 0) {
        return;
    }
    //if (!list && list.length === 0) {
    //    return;
    //}
    for (var i in list) {
        let setNavMenuActive = window.sessionStorage.getItem('setNavMenuActive');

        if (!document.body.classList.contains('ncf-admin-embedded') && setNavMenuActive && setNavMenuActive !== "null" && list[i].menuName === setNavMenuActive) {
            window.sessionStorage.setItem('setNavMenuActive', null);
            if ((list[i].children || []).length > 0) {
                window.sessionStorage.setItem('activeMenu', list[i].children[0].id);
            } else {
                window.sessionStorage.setItem('activeMenu', list[i].id);
            }
        }
        list[i].index = list[i].id;
        myfunctionMain(list[i].children || []);
    }
}
