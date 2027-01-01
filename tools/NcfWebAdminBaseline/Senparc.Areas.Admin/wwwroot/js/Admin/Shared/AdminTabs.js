


// /Admin/Index?ncfShell=1#/Admin/NeuCharChat/Chat?sessionId=15&mode=1#session-15

(function (root) {
    'use strict';

    var moduleColor = root.NcfAdminModuleColor;
    if (!moduleColor && typeof module !== 'undefined' && module.exports) {
        moduleColor = require('./AdminModuleColor.js');
    }

    var MAX_ADMIN_TABS = 16;
    var MAX_PINNED_TABS = 3;
    var STORAGE_KEY = 'ncf.admin.pageTabs';
    var STRIPPED_PARAMS = { embedded: true, ncfShell: true, ncfOpen: true, ncfTab: true };
    var moduleNameCache = Object.create(null);
    var moduleNameRequests = Object.create(null);

    function textOf(name, fallback) {
        var bag = root.NCF_ADMIN_TABS_TEXT || {};
        return bag[name] || fallback;
    }

    function parseAdminUrl(input, baseHref) {
        if (input === undefined || input === null) {
            return null;
        }
        var raw = String(input).trim();
        if (!raw || raw.charAt(0) === '#' || /^\s*javascript:/i.test(raw)) {
            return null;
        }

        var base = baseHref || 'http://localhost/Admin/Index';
        var url;
        try {
            url = new URL(raw, base);
        } catch (error) {
            return null;
        }
        var baseUrl;
        try {
            baseUrl = new URL(base);
        } catch (error) {
            return null;
        }
        if (url.origin !== baseUrl.origin) {
            return null;
        }

        var path = String(url.pathname || '').replace(/\/+$/, '') || '/';
        if (/^\/admin$/i.test(path)) {
            path = '/Admin/Index';
        }
        if (!/^\/admin(\/|$)/i.test(path)) {
            return null;
        }
        if (/^\/admin\/login(\/|$)/i.test(path)) {
            return null;
        }

        var pairs = [];
        var hasHandler = false;
        url.searchParams.forEach(function (value, key) {
            if (Object.prototype.hasOwnProperty.call(STRIPPED_PARAMS, key)) {
                return;
            }
            if (String(key).toLowerCase() === 'handler') {
                hasHandler = true;
            }
            pairs.push([String(key), String(value)]);
        });
        pairs.sort(function (left, right) {
            if (left[0] === right[0]) {
                return left[1] < right[1] ? -1 : left[1] > right[1] ? 1 : 0;
            }
            return left[0] < right[0] ? -1 : 1;
        });

        var query = pairs.map(function (pair) {
            return encodeURIComponent(pair[0]) + '=' + encodeURIComponent(pair[1]);
        }).join('&');
        var hash = url.hash || '';
        var canonical = path + (query ? '?' + query : '') + hash;
        var framePairs = pairs.concat([['embedded', '1'], ['ncfTab', '1']]);
        framePairs.sort(function (left, right) {
            if (left[0] === right[0]) {
                return left[1] < right[1] ? -1 : left[1] > right[1] ? 1 : 0;
            }
            return left[0] < right[0] ? -1 : 1;
        });
        var frameQuery = framePairs.map(function (pair) {
            return encodeURIComponent(pair[0]) + '=' + encodeURIComponent(pair[1]);
        }).join('&');

        return {
            id: (path + (query ? '?' + query : '')).toLowerCase(),
            url: canonical,
            frameUrl: path + '?' + frameQuery + hash,
            path: path,
            hijack: !hasHandler
        };
    }

    function titleFromPath(parsed, untitled) {
        var parts = String(parsed && parsed.path || '').split('/').filter(Boolean);
        if (!parts.length) {
            return untitled;
        }
        try {
            return decodeURIComponent(parts[parts.length - 1]);
        } catch (error) {
            return parts[parts.length - 1];
        }
    }

    function uidFromUrl(rawUrl, baseHref) {
        if (!rawUrl) {
            return '';
        }
        try {
            var url = new URL(String(rawUrl), baseHref || 'http://localhost/Admin/Index');
            var uid = String(url.searchParams.get('uid') || '').trim();
            return /^(undefined|null)$/i.test(uid) ? '' : uid;
        } catch (error) {
            return '';
        }
    }

    function moduleUidFromUrl(rawUrl, baseHref) {
        if (!rawUrl) {
            return '';
        }
        try {
            var url = new URL(String(rawUrl), baseHref || 'http://localhost/Admin/Index');
            var moduleUid = String(url.searchParams.get('moduleUid') || url.searchParams.get('uid') || '').trim();
            return /^(undefined|null)$/i.test(moduleUid) ? '' : moduleUid;
        } catch (error) {
            return '';
        }
    }

    function moduleUidForTab(tab, baseHref) {
        return String(tab && tab.moduleUid || moduleUidFromUrl(
            tab && (tab.address || tab.url),
            baseHref)).trim();
    }

    function unwrapModuleDetail(response) {
        var payload = response && response.data;
        if (payload && Object.prototype.hasOwnProperty.call(payload, 'data')) {
            payload = payload.data;
        }
        var module = payload && payload.xncfModule;
        var register = payload && payload.xncfRegister;
        return module && (module.menuName || module.name)
            || register && (register.menuName || register.name)
            || '';
    }

    function applyModuleName(state, moduleUid, moduleName, baseHref) {
        var current = cloneState(state);
        var changed = false;
        current.tabs.forEach(function (tab) {
            if (moduleUidForTab(tab, baseHref).toLowerCase() !== moduleUid.toLowerCase()) {
                return;
            }
            if (tab.moduleUid !== moduleUid) {
                tab.moduleUid = moduleUid;
                changed = true;
            }
            if (tab.moduleName !== moduleName) {
                tab.moduleName = moduleName;
                changed = true;
            }
            if (!tab.menuPath.length) {
                tab.menuPath = [moduleName];
                changed = true;
            }
            var accentColor = accentColorFromUid(moduleUid);
            if (tab.accentColor !== accentColor) {
                tab.accentColor = accentColor;
                changed = true;
            }
        });
        return { state: current, changed: changed };
    }

    function requestModuleName(moduleUid, baseHref) {
        var key = moduleUid.toLowerCase();
        if (!moduleUid || moduleNameCache[key] || moduleNameRequests[key] ||
            !root.service || typeof root.service.get !== 'function') {
            return;
        }
        moduleNameRequests[key] = true;
        root.service.get('/Admin/XncfModule/Start?handler=Detail&uid=' + encodeURIComponent(moduleUid))
            .then(function (response) {
                var moduleName = unwrapModuleDetail(response);
                if (!moduleName) {
                    return;
                }
                moduleNameCache[key] = moduleName;
                var resolved = applyModuleName(snapshot(), moduleUid, moduleName, baseHref);
                if (resolved.changed) {
                    publish(resolved.state, 'module-name');
                }
            })
            .catch(function (error) {
                console.debug('[NCF][AdminTabs] Unable to load module name', error && error.message);
            })
            .finally(function () {
                delete moduleNameRequests[key];
            });
    }

    function resolveModuleNames(state, baseHref) {
        var current = cloneState(state);
        var changed = false;
        var requested = Object.create(null);
        current.tabs.forEach(function (tab) {
            if (tab.isShell) {
                return;
            }
            var moduleUid = moduleUidForTab(tab, baseHref);
            if (!moduleUid) {
                return;
            }
            var key = moduleUid.toLowerCase();
            if (!tab.moduleUid) {
                tab.moduleUid = moduleUid;
                changed = true;
            }
            if (moduleNameCache[key] && tab.moduleName !== moduleNameCache[key]) {
                tab.moduleName = moduleNameCache[key];
                tab.accentColor = accentColorFromUid(moduleUid);
                changed = true;
            }
            if (moduleNameCache[key] && !tab.menuPath.length) {
                tab.menuPath = [moduleNameCache[key]];
                changed = true;
            }
            if (!requested[key]) {
                requested[key] = true;
                requestModuleName(moduleUid, baseHref);
            }
        });
        return { state: current, changed: changed };
    }

    function accentColorFromUid(uid) {
        return moduleColor.fromUid(uid) || '#c0c4cc';
    }

    function cloneModuleLinks(links) {
        return (links || []).map(function (link) {
            return {
                id: link.id,
                title: link.title,
                url: link.url
            };
        });
    }

    function cloneMenuPath(path) {
        var seen = Object.create(null);
        return (Array.isArray(path) ? path : []).map(function (item) {
            return String(item || '').trim();
        }).filter(function (item) {
            var key = item.toLowerCase();
            if (!item || seen[key]) {
                return false;
            }
            seen[key] = true;
            return true;
        });
    }

    function cloneState(state) {
        return {
            enabled: !!state.enabled,
            shellId: state.shellId,
            activeId: state.activeId,
            maximized: !!state.maximized,
            maximizedTabId: state.maximizedTabId || '',
            splitLeftId: state.splitLeftId || '',
            splitRightId: state.splitRightId || '',
            splitPinnedId: state.splitPinnedId || '',
            splitActive: !!state.splitActive,
            splitRatio: normalizeSplitRatio(state.splitRatio),
            splitGroups: cloneSplitGroups(state.splitGroups, state),
            tabs: (state.tabs || []).map(function (tab) {
                return {
                    id: tab.id,
                    url: tab.url,
                    address: tab.address || tab.url,
                    frameUrl: tab.frameUrl,
                    title: tab.title,
                    menuIndex: tab.menuIndex || null,
                    moduleName: tab.moduleName || '',
                    moduleUid: tab.moduleUid || '',
                    moduleLinks: cloneModuleLinks(tab.moduleLinks),
                    menuPath: cloneMenuPath(tab.menuPath),
                    accentColor: tab.accentColor || '#c0c4cc',
                    titleSource: tab.titleSource || 'path',
                    sourceTabId: tab.sourceTabId || '',
                    sourceTabUrl: tab.sourceTabUrl || '',
                    sourceTabTitle: tab.sourceTabTitle || '',
                    sourceTabMenuIndex: tab.sourceTabMenuIndex || null,
                    sourceTabModuleName: tab.sourceTabModuleName || '',
                    isShell: !!tab.isShell,
                    pinned: !!tab.pinned,
                    loaded: !!tab.loaded,
                    openedAt: tab.openedAt || 0
                };
            })
        };
    }

    function normalizeSplitRatio(value) {
        if (value === undefined || value === null || value === '') {
            return 50;
        }
        var ratio = Number(value);
        return isFinite(ratio) ? Math.min(76, Math.max(24, ratio)) : 50;
    }

    function splitGroupKey(leftId, rightId) {
        return [leftId, rightId].sort().join('\u001f');
    }

    function cloneSplitGroups(groups, state) {
        var source = Array.isArray(groups) ? groups : [];
        if (!source.length && state && state.splitLeftId && state.splitRightId) {
            source = [{
                leftId: state.splitLeftId,
                rightId: state.splitRightId,
                fixedId: state.splitPinnedId,
                ratio: state.splitRatio
            }];
        }
        return source.filter(function (group) {
            return group && group.leftId && group.rightId && group.leftId !== group.rightId;
        }).map(function (group) {
            return {
                leftId: group.leftId,
                rightId: group.rightId,
                fixedId: group.fixedId || '',
                ratio: normalizeSplitRatio(group.ratio)
            };
        });
    }

    function splitGroupForTab(state, id) {
        return (state.splitGroups || []).find(function (group) {
            return group.leftId === id || group.rightId === id;
        }) || null;
    }

    function activeSplitGroup(state) {
        if (!state.splitLeftId || !state.splitRightId) {
            return null;
        }
        return (state.splitGroups || []).find(function (group) {
            return group.leftId === state.splitLeftId && group.rightId === state.splitRightId;
        }) || null;
    }

    function isTabCrumbVisible(state, id) {
        var current = state || {};
        var splitActive = !!(current.splitActive && current.splitLeftId && current.splitRightId);
        var hoveredId = current.hoveredTabId || '';
        if (hoveredId) {
            if (splitActive &&
                (hoveredId === current.splitLeftId || hoveredId === current.splitRightId)) {
                return id === current.splitLeftId || id === current.splitRightId;
            }
            return id === hoveredId;
        }
        return splitActive
            ? id === current.splitLeftId || id === current.splitRightId
            : id === current.activeId;
    }

    function saveActiveSplit(state) {
        var group = activeSplitGroup(state);
        if (!group) {
            return;
        }
        group.fixedId = state.splitPinnedId || '';
        group.ratio = normalizeSplitRatio(state.splitRatio);
    }

    function setSplitRatio(state, value) {
        state.splitRatio = normalizeSplitRatio(value);
        saveActiveSplit(state);
        return state;
    }

    function selectSplitGroup(state, group, active) {
        state.splitLeftId = group.leftId;
        state.splitRightId = group.rightId;
        state.splitPinnedId = group.fixedId || '';
        state.splitRatio = normalizeSplitRatio(group.ratio);
        state.splitActive = active !== false;
        state.tabs.forEach(function (tab) {
            if (tab.id === group.leftId || tab.id === group.rightId) {
                tab.loaded = true;
            }
        });
        return state;
    }

    function deactivateSplit(state) {
        saveActiveSplit(state);
        state.splitActive = false;
        return state;
    }

    function removeSplitGroup(state, group) {
        if (!group) {
            return;
        }
        state.splitGroups = state.splitGroups.filter(function (item) {
            return splitGroupKey(item.leftId, item.rightId) !== splitGroupKey(group.leftId, group.rightId);
        });
        if (state.splitLeftId === group.leftId && state.splitRightId === group.rightId) {
            state.splitLeftId = '';
            state.splitRightId = '';
            state.splitPinnedId = '';
            state.splitActive = false;
        }
    }

    function normalizeSplitGroups(state) {
        state.splitGroups = cloneSplitGroups(state.splitGroups, state).filter(function (group) {
            var left = state.tabs.find(function (tab) { return tab.id === group.leftId; });
            var right = state.tabs.find(function (tab) { return tab.id === group.rightId; });
            return left && right && !left.isShell && !right.isShell;
        });
        var claimed = Object.create(null);
        state.splitGroups = state.splitGroups.filter(function (group) {
            if (claimed[group.leftId] || claimed[group.rightId]) {
                return false;
            }
            claimed[group.leftId] = true;
            claimed[group.rightId] = true;
            if (group.fixedId !== group.leftId && group.fixedId !== group.rightId) {
                group.fixedId = '';
            }
            var left = state.tabs.find(function (tab) { return tab.id === group.leftId; });
            var right = state.tabs.find(function (tab) { return tab.id === group.rightId; });
            if (left.pinned || right.pinned) {
                left.pinned = true;
                right.pinned = true;
            }
            return true;
        });
        if (!activeSplitGroup(state)) {
            state.splitLeftId = '';
            state.splitRightId = '';
            state.splitPinnedId = '';
            state.splitActive = false;
        } else {
            var selected = activeSplitGroup(state);
            state.splitPinnedId = selected.fixedId || '';
            if (state.splitPinnedId !== selected.leftId && state.splitPinnedId !== selected.rightId) {
                state.splitPinnedId = '';
            }
        }
        arrangeSplitTabs(state);
        return state;
    }

    function arrangeSplitTabs(state) {
        (state.splitGroups || []).forEach(function (group) {
            var left = state.tabs.find(function (tab) { return tab.id === group.leftId; });
            var right = state.tabs.find(function (tab) { return tab.id === group.rightId; });
            if (!left || !right) {
                return;
            }
            var rightIndex = state.tabs.indexOf(right);
            state.tabs.splice(rightIndex, 1);
            var leftIndex = state.tabs.findIndex(function (tab) { return tab.id === group.leftId; });
            state.tabs.splice(leftIndex + 1, 0, right);
        });
        return state;
    }

    function applySplit(state, leftId, rightId, pinnedId) {
        var existingGroup = splitGroupForTab(state, leftId);
        if (existingGroup) {
            removeSplitGroup(state, existingGroup);
        }
        existingGroup = splitGroupForTab(state, rightId);
        if (existingGroup) {
            removeSplitGroup(state, existingGroup);
        }
        var left = state.tabs.find(function (tab) { return tab.id === leftId; });
        var right = state.tabs.find(function (tab) { return tab.id === rightId; });
        var groupPinned = !!(left && left.pinned || right && right.pinned);
        if (left && right && groupPinned) {
            left.pinned = true;
            right.pinned = true;
        }
        var group = {
            leftId: leftId,
            rightId: rightId,
            fixedId: pinnedId || '',
            ratio: normalizeSplitRatio(state.splitRatio)
        };
        state.splitGroups.push(group);
        state.splitLeftId = leftId;
        state.splitRightId = rightId;
        state.splitPinnedId = group.fixedId;
        state.splitActive = true;
        state.tabs.forEach(function (tab) {
            if (tab.id === leftId || tab.id === rightId) {
                tab.loaded = true;
            }
        });
        return arrangeSplitTabs(state);
    }

    function routeOpenedTab(state, id) {
        if (id === state.shellId) {
            deactivateSplit(state);
            state.activeId = id;
            return state;
        }
        var group = splitGroupForTab(state, id);
        if (group) {
            selectSplitGroup(state, group, true);
            state.activeId = id;
            return state;
        }
        var currentGroup = activeSplitGroup(state);
        if (currentGroup && currentGroup.fixedId) {
            selectSplitGroup(state, currentGroup, true);
            var replaceId = currentGroup.fixedId === currentGroup.leftId
                ? currentGroup.rightId
                : currentGroup.leftId;
            if (id !== replaceId) {
                var previous = state.tabs.find(function (tab) { return tab.id === replaceId; });
                var wasGroupPinned = !!(state.tabs.find(function (tab) {
                    return tab.id === currentGroup.leftId;
                }) || {}).pinned;
                if (previous) {
                    previous.pinned = false;
                }
                currentGroup[currentGroup.leftId === replaceId ? 'leftId' : 'rightId'] = id;
                currentGroup.ratio = state.splitRatio;
                state.splitLeftId = currentGroup.leftId;
                state.splitRightId = currentGroup.rightId;
                state.splitPinnedId = currentGroup.fixedId;
                state.splitActive = true;
                var replacement = state.tabs.find(function (tab) { return tab.id === id; });
                if (replacement && state.tabs.some(function (tab) {
                    return tab.id === currentGroup.leftId || tab.id === currentGroup.rightId;
                })) {
                    replacement.loaded = true;
                    replacement.pinned = wasGroupPinned;
                }
                arrangeSplitTabs(state);
            }
            state.activeId = id;
            return state;
        }
        deactivateSplit(state);
        state.activeId = id;
        return state;
    }

    function normalizePinnedTabs(tabs, splitGroups) {
        var pinnedCount = 0;
        var grouped = Object.create(null);
        (splitGroups || []).forEach(function (group) {
            grouped[group.leftId] = group;
            grouped[group.rightId] = group;
        });
        var countedGroups = Object.create(null);
        (tabs || []).forEach(function (tab) {
            if (tab.isShell || !tab.pinned) {
                return;
            }
            var group = grouped[tab.id];
            if (group) {
                var key = splitGroupKey(group.leftId, group.rightId);
                if (countedGroups[key]) {
                    return;
                }
                countedGroups[key] = true;
                pinnedCount += 1;
                var left = tabs.find(function (item) { return item.id === group.leftId; });
                var right = tabs.find(function (item) { return item.id === group.rightId; });
                if (pinnedCount <= MAX_PINNED_TABS) {
                    if (left) left.pinned = true;
                    if (right) right.pinned = true;
                } else {
                    if (left) left.pinned = false;
                    if (right) right.pinned = false;
                }
                return;
            }
            pinnedCount += 1;
            if (pinnedCount > MAX_PINNED_TABS) {
                tab.pinned = false;
            }
        });
        return tabs;
    }

    function trimTabs(tabs, activeId, shellId) {
        var copy = tabs.slice();
        while (copy.length > MAX_ADMIN_TABS) {
            var index = -1;
            var oldest = Infinity;
            copy.forEach(function (tab, tabIndex) {
                if (tab.id === activeId || tab.id === shellId || tab.isShell || tab.pinned) {
                    return;
                }
                var openedAt = tab.openedAt || 0;
                if (openedAt < oldest) {
                    oldest = openedAt;
                    index = tabIndex;
                }
            });
            if (index < 0) {
                break;
            }
            copy.splice(index, 1);
        }
        return copy;
    }

    function createTab(parsed, options) {
        var untitled = options.untitled || 'Untitled';
        var isShell = parsed.id === options.shellId;
        return {
            id: parsed.id,
            url: parsed.url,
            address: parsed.url,
            frameUrl: parsed.frameUrl,
            title: isShell ? (options.homeTitle || untitled) : (options.title || titleFromPath(parsed, untitled)),
            menuIndex: options.menuIndex ? String(options.menuIndex) : null,
            moduleName: options.moduleName || '',
            moduleUid: options.moduleUid || '',
            moduleLinks: cloneModuleLinks(options.moduleLinks),
            menuPath: cloneMenuPath(options.menuPath),
            accentColor: options.accentColor || accentColorFromUid(options.moduleUid),
            titleSource: isShell ? 'shell' : (options.titleSource || 'path'),
            sourceTabId: options.sourceTabId || '',
            sourceTabUrl: options.sourceTabUrl || '',
            sourceTabTitle: options.sourceTabTitle || '',
            sourceTabMenuIndex: options.sourceTabMenuIndex || null,
            sourceTabModuleName: options.sourceTabModuleName || '',
            isShell: isShell,
            pinned: !isShell && !!options.pinned,
            loaded: !isShell && !!options.loaded,
            openedAt: options.openedAt || 0
        };
    }

    function pinHomeTab(tabs) {
        var home = null;
        var rest = [];
        (tabs || []).forEach(function (tab) {
            if (tab.isShell && !home) {
                home = tab;
            } else {
                rest.push(tab);
            }
        });
        return home ? [home].concat(rest) : (tabs || []);
    }

    function createInitialState(options) {
        var settings = options || {};
        var shell = parseAdminUrl(settings.shellHref, settings.shellHref);
        if (!shell || !shell.hijack) {
            return { enabled: false, shellId: '', activeId: '', tabs: [] };
        }

        var untitled = settings.untitledTitle || 'Untitled';
        var homeTitle = settings.homeTitle || 'Home';
        var tabs = [];
        var seen = {};

        function pushTab(tab) {
            if (!tab || seen[tab.id]) {
                return;
            }
            seen[tab.id] = true;
            tabs.push(tab);
        }

        (settings.storedTabs || []).forEach(function (item) {
            var parsed = parseAdminUrl(item && item.url, settings.shellHref);
            if (!parsed || !parsed.hijack) {
                return;
            }
            var restored = createTab(parsed, {
                shellId: shell.id,
                title: item.title,
                menuIndex: item.menuIndex,
                moduleName: item.moduleName,
                moduleUid: item.moduleUid,
                moduleLinks: item.moduleLinks,
                menuPath: item.menuPath,
                accentColor: item.accentColor,
                titleSource: item.titleSource,
                sourceTabId: item.sourceTabId,
                sourceTabUrl: item.sourceTabUrl,
                sourceTabTitle: item.sourceTabTitle,
                sourceTabMenuIndex: item.sourceTabMenuIndex,
                sourceTabModuleName: item.sourceTabModuleName,
                pinned: item.pinned,
                untitled: untitled,
                homeTitle: homeTitle,
                openedAt: item.openedAt || 0,
                loaded: false
            });
            var storedAddress = parseAdminUrl(item.address, settings.shellHref);
            if (storedAddress && storedAddress.hijack && !restored.isShell) {
                restored.address = storedAddress.url;
                restored.frameUrl = storedAddress.frameUrl;
            }
            pushTab(restored);
        });

        if (!seen[shell.id]) {
            tabs.unshift(createTab(shell, {
                shellId: shell.id,
                title: homeTitle,
                untitled: untitled,
                homeTitle: homeTitle,
                openedAt: 0,
                loaded: false
            }));
            seen[shell.id] = true;
        }

        tabs.forEach(function (tab) {
            tab.isShell = tab.id === shell.id;
            if (tab.isShell) {
                tab.loaded = false;
                tab.title = homeTitle;
            }
        });
        var splitGroups = cloneSplitGroups(settings.splitGroups, settings);
        tabs = pinHomeTab(normalizePinnedTabs(tabs, splitGroups));

        var activeId = shell.id;
        var opened = settings.openUrl ? parseAdminUrl(settings.openUrl, settings.shellHref) : null;
        if (opened && opened.hijack) {
            var exact = null;
            var samePath = [];
            tabs.forEach(function (tab) {
                if (tab.id === opened.id) {
                    exact = tab;
                }
                if (!tab.isShell && tabPath(tab).toLowerCase() === opened.path.toLowerCase()) {
                    samePath.push(tab);
                }
            });
            var adopted = exact || (samePath.length === 1 ? samePath[0] : null);
            if (adopted) {
                adopted.address = opened.url;
                if (!adopted.isShell && !adopted.loaded) {
                    adopted.frameUrl = opened.frameUrl;
                }
                activeId = adopted.id;
            } else if (!seen[opened.id]) {
                pushTab(createTab(opened, {
                    shellId: shell.id,
                    untitled: untitled,
                    homeTitle: homeTitle,
                    openedAt: settings.now || 0,
                    loaded: opened.id !== shell.id
                }));
                activeId = opened.id;
            } else {
                activeId = opened.id;
            }
        } else if (settings.activeId && seen[settings.activeId]) {
            activeId = settings.activeId;
        }

        tabs.forEach(function (tab) {
            if (tab.id === activeId && !tab.isShell) {
                tab.loaded = true;
            }
        });

        var initialState = normalizeSplitGroups({
            enabled: true,
            shellId: shell.id,
            activeId: activeId,
            maximized: false,
            maximizedTabId: '',
            splitLeftId: settings.splitLeftId || '',
            splitRightId: settings.splitRightId || '',
            splitPinnedId: settings.splitPinnedId || '',
            splitActive: !!settings.splitActive,
            splitRatio: normalizeSplitRatio(settings.splitRatio),
            splitGroups: splitGroups,
            tabs: pinHomeTab(normalizePinnedTabs(
                trimTabs(tabs, activeId, shell.id), splitGroups))
        });
        return routeOpenedTab(initialState, activeId);
    }

    function openTab(state, rawUrl, title, menuIndex, now, baseHref) {
        var current = cloneState(state || { enabled: true, shellId: '', activeId: '', tabs: [] });
        var parsed = parseAdminUrl(rawUrl, baseHref || 'http://localhost/Admin/Index');
        if (!parsed || !parsed.hijack) {
            return { state: current, handled: false, tab: null };
        }

        var source = null;
        current.tabs.forEach(function (tab) {
            if (tab.id === current.activeId && tab.id !== parsed.id) {
                source = tab;
            }
        });
        var hasMenuTitle = menuIndex !== undefined && menuIndex !== null && menuIndex !== '';
        var hasExplicitTitle = !!String(title || '').trim();

        var existing = null;
        current.tabs.forEach(function (tab) {
            if (tab.id === parsed.id) {
                existing = tab;
            }
        });
        if (existing) {
            if (title && !existing.isShell &&
                (hasMenuTitle || existing.titleSource === 'path')) {
                existing.title = title;
                existing.titleSource = hasMenuTitle ? 'menu' : 'page';
            }
            if (hasMenuTitle) {
                existing.menuIndex = String(menuIndex);
            }
            if (source) {
                existing.sourceTabId = source.id;
                existing.sourceTabUrl = source.address || source.url;
                existing.sourceTabTitle = source.title;
                existing.sourceTabMenuIndex = source.menuIndex || null;
                existing.sourceTabModuleName = source.moduleName || '';
            }
            if (!existing.isShell) {
                existing.loaded = true;
            }
            routeOpenedTab(current, existing.id);
            return { state: current, handled: true, tab: existing };
        }

        var created = createTab(parsed, {
            shellId: current.shellId,
            title: hasMenuTitle || hasExplicitTitle
                ? title
                : titleFromPath(parsed, textOf('untitled', 'Untitled')),
            titleSource: hasMenuTitle ? 'menu' : (hasExplicitTitle ? 'page' : 'path'),
            menuIndex: menuIndex,
            moduleName: source && source.moduleName,
            moduleUid: source && source.moduleUid || moduleUidFromUrl(parsed.url, baseHref),
            moduleLinks: source && source.moduleLinks,
            menuPath: source && source.menuPath,
            accentColor: source && source.moduleUid ? source.accentColor : null,
            sourceTabId: source && source.id,
            sourceTabUrl: source && (source.address || source.url),
            sourceTabTitle: source && source.title,
            sourceTabMenuIndex: source && source.menuIndex,
            sourceTabModuleName: source && source.moduleName,
            untitled: textOf('untitled', 'Untitled'),
            homeTitle: textOf('home', 'Home'),
            openedAt: now || 0,
            loaded: true
        });
        current.tabs.push(created);
        routeOpenedTab(current, created.id);
        normalizeSplitGroups(current);
        current.tabs = pinHomeTab(normalizePinnedTabs(
            trimTabs(current.tabs, current.activeId, current.shellId), current.splitGroups));
        normalizeSplitGroups(current);
        var active = null;
        current.tabs.forEach(function (tab) {
            if (tab.id === current.activeId) {
                active = tab;
            }
        });
        return { state: current, handled: !!active, tab: active };
    }

    function activateTab(state, id) {
        var current = cloneState(state);
        var found = null;
        current.tabs.forEach(function (tab) {
            if (tab.id === id) {
                found = tab;
                if (!tab.isShell) {
                    tab.loaded = true;
                }
            }
        });
        if (!found) {
            return current;
        }
        routeOpenedTab(current, found.id);
        return current;
    }

    function splitTabs(state, id) {
        var current = cloneState(state);
        var target = current.tabs.find(function (tab) { return tab.id === id; });
        if (!target || target.isShell) {
            return { state: current, changed: false };
        }
        var existingGroup = splitGroupForTab(current, id);
        if (existingGroup) {
            selectSplitGroup(current, existingGroup, true);
            current.activeId = id;
            return { state: current, changed: true };
        }
        var currentGroup = activeSplitGroup(current);
        if (current.splitActive && currentGroup && currentGroup.fixedId) {
            var fixed = currentGroup.fixedId;
            var leftId = fixed === currentGroup.leftId ? fixed : id;
            var rightId = fixed === currentGroup.rightId ? fixed : id;
            applySplit(current, leftId, rightId, fixed);
            current.activeId = id;
            return { state: current, changed: true };
        }
        var partner = current.tabs.find(function (tab) {
            return !tab.isShell && tab.id === current.activeId && tab.id !== id;
        });
        if (!partner) {
            for (var index = current.tabs.length - 1; index >= 0; index -= 1) {
                if (!current.tabs[index].isShell && current.tabs[index].id !== id) {
                    partner = current.tabs[index];
                    break;
                }
            }
        }
        if (!partner) {
            return { state: current, changed: false };
        }
        var overlappingGroup = splitGroupForTab(current, partner.id);
        if (overlappingGroup) {
            removeSplitGroup(current, overlappingGroup);
        }
        var left = partner;
        var right = target;
        if (target.pinned && !partner.pinned) {
            left = target;
            right = partner;
        }
        applySplit(current, left.id, right.id, '');
        normalizeSplitGroups(current);
        current.activeId = target.id;
        return { state: current, changed: true };
    }

    function toggleSplitPinned(state, id) {
        var current = cloneState(state);
        var group = splitGroupForTab(current, id);
        if (!group) {
            return { state: current, changed: false, pinned: false };
        }
        group.fixedId = group.fixedId === id ? '' : id;
        if (current.splitLeftId === group.leftId && current.splitRightId === group.rightId) {
            selectSplitGroup(current, group, true);
            current.activeId = id;
        }
        saveActiveSplit(current);
        return { state: current, changed: true, pinned: group.fixedId === id };
    }

    function exitSplit(state, id) {
        var current = cloneState(state);
        var group = id ? splitGroupForTab(current, id) : activeSplitGroup(current);
        removeSplitGroup(current, group);
        normalizeSplitGroups(current);
        return current;
    }

    function reorderTab(state, sourceId, targetId, after) {
        var current = cloneState(state);
        if (sourceId === targetId) {
            return current;
        }
        var source = current.tabs.find(function (tab) { return tab.id === sourceId; });
        var target = current.tabs.find(function (tab) { return tab.id === targetId; });
        if (!source || !target || source.isShell || target.isShell) {
            return current;
        }
        var sourceGroup = splitGroupForTab(current, source.id);
        var targetGroup = splitGroupForTab(current, target.id);
        var splitHasPinnedTab = current.tabs.some(function (tab) {
            return tab.pinned && splitGroupForTab(current, tab.id);
        });
        function inPinnedDisplayGroup(tab) {
            return tab.pinned || (splitHasPinnedTab &&
                !!splitGroupForTab(current, tab.id));
        }
        if (inPinnedDisplayGroup(source) !== inPinnedDisplayGroup(target)) {
            return current;
        }
        var movingIds = [source.id];
        if (sourceGroup) {
            movingIds = [sourceGroup.leftId, sourceGroup.rightId];
        }
        if (movingIds.indexOf(target.id) >= 0) {
            return current;
        }
        var moving = current.tabs.filter(function (tab) { return movingIds.indexOf(tab.id) >= 0; });
        if (movingIds.indexOf(target.id) >= 0 || targetGroup) {
            return current;
        }
        current.tabs = current.tabs.filter(function (tab) { return movingIds.indexOf(tab.id) < 0; });
        var targetIndex = current.tabs.findIndex(function (tab) { return tab.id === target.id; });
        var insertAt = targetIndex + (after ? 1 : 0);
        current.tabs.splice.apply(current.tabs, [insertAt, 0].concat(moving));
        current.tabs = pinHomeTab(current.tabs);
        return current;
    }

    function closeTab(state, id) {
        var current = cloneState(state);
        if (current.tabs.length <= 1) {
            return current;
        }
        var index = -1;
        current.tabs.forEach(function (tab, tabIndex) {
            if (tab.id === id) {
                index = tabIndex;
            }
        });
        if (index < 0 || current.tabs[index].isShell) {
            return current;
        }
        var closingActive = current.activeId === id;
        var closingMaximized = current.maximizedTabId === id;
        var removedGroups = current.splitGroups.filter(function (group) {
            return group.leftId === id || group.rightId === id;
        });
        removedGroups.forEach(function (group) { removeSplitGroup(current, group); });
        current.tabs.splice(index, 1);
        if (closingMaximized) {
            current.maximized = false;
            current.maximizedTabId = '';
        }
        if (closingActive) {
            var neighbor = current.tabs[index] || current.tabs[index - 1] || current.tabs[0];
            current.activeId = neighbor.id;
            current.tabs.forEach(function (tab) {
                if (tab.id === current.activeId && !tab.isShell) {
                    tab.loaded = true;
                }
            });
            routeOpenedTab(current, neighbor.id);
        }
        return current;
    }

    function closeOtherTabs(state, id) {
        var current = cloneState(state);
        var target = null;
        current.tabs.forEach(function (tab) {
            if (tab.id === id) {
                target = tab;
            }
        });
        if (!target) {
            return current;
        }

        var targetGroup = splitGroupForTab(current, target.id);
        current.tabs = current.tabs.filter(function (tab) {
            return tab.isShell || tab.pinned || tab.id === target.id
                || targetGroup && (tab.id === targetGroup.leftId || tab.id === targetGroup.rightId);
        });
        normalizeSplitGroups(current);
        current.activeId = target.id;
        current.tabs.forEach(function (tab) {
            if (tab.id === current.activeId && !tab.isShell) {
                tab.loaded = true;
            }
        });
        routeOpenedTab(current, current.activeId);
        if (current.maximizedTabId && !current.tabs.some(function (tab) {
            return tab.id === current.maximizedTabId;
        })) {
            current.maximized = false;
            current.maximizedTabId = '';
        }
        return normalizeSplitGroups(current);
    }

    function toggleTabPinned(state, id) {
        var current = cloneState(state);
        var target = null;
        current.tabs.forEach(function (tab) {
            if (tab.id === id) {
                target = tab;
            }
        });
        if (!target || target.isShell) {
            return { state: current, changed: false, pinned: false, limitReached: false, tab: target };
        }
        var group = splitGroupForTab(current, id);
        var targets = group
            ? current.tabs.filter(function (tab) { return tab.id === group.leftId || tab.id === group.rightId; })
            : [target];
        var currentlyPinned = targets.some(function (tab) { return tab.pinned; });
        if (!currentlyPinned) {
            var pinnedCount = countPinnedUnits(current, group);
            if (pinnedCount >= MAX_PINNED_TABS) {
                return { state: current, changed: false, pinned: false, limitReached: true, tab: target };
            }
        }
        targets.forEach(function (tab) { tab.pinned = !currentlyPinned; });
        normalizeSplitGroups(current);
        arrangeSplitTabs(current);
        return {
            state: current,
            changed: true,
            pinned: !currentlyPinned,
            limitReached: false,
            tab: target
        };
    }

    function countPinnedUnits(state, excludedGroup) {
        var seen = Object.create(null);
        var count = 0;
        state.tabs.forEach(function (tab) {
            if (!tab.pinned || tab.isShell) {
                return;
            }
            var group = splitGroupForTab(state, tab.id);
            if (group) {
                if (excludedGroup && splitGroupKey(group.leftId, group.rightId) ===
                    splitGroupKey(excludedGroup.leftId, excludedGroup.rightId)) {
                    return;
                }
                var key = splitGroupKey(group.leftId, group.rightId);
                if (seen[key]) {
                    return;
                }
                seen[key] = true;
            }
            count += 1;
        });
        return count;
    }

    function toggleTabMaximized(state, id) {
        var current = cloneState(state);
        var target = current.tabs.find(function (tab) { return tab.id === id; });
        if (!target || target.isShell) {
            return current;
        }
        if (current.maximized && current.maximizedTabId === id) {
            current.maximized = false;
            current.maximizedTabId = '';
            return current;
        }
        current = activateTab(current, id);
        current.maximized = true;
        current.maximizedTabId = id;
        return current;
    }

    function eachMenu(list, visit) {
        (list || []).forEach(function (item) {
            visit(item);
            if (item && item.children && item.children.length) {
                eachMenu(item.children, visit);
            }
        });
    }

    function collectModuleLinks(moduleNode, baseHref) {
        var links = [];
        var seen = {};
        function collect(node) {
            if (!node) {
                return;
            }
            if (node.url) {
                var parsed = parseAdminUrl(node.url, baseHref || 'http://localhost/Admin/Index');
                if (parsed && parsed.hijack && !seen[parsed.id]) {
                    seen[parsed.id] = true;
                    links.push({
                        id: node.id,
                        title: node.menuName || titleFromPath(parsed, 'Untitled'),
                        url: node.url
                    });
                }
            }
            (node.children || []).forEach(collect);
        }
        collect(moduleNode);
        return links;
    }

    function buildMenuIndex(menuList, baseHref) {
        var byUrl = {};
        function visit(list, ancestors) {
            (list || []).forEach(function (item) {
                var chain = (ancestors || []).concat([item]);
                var moduleNode = null;
                for (var index = chain.length - 1; index >= 0; index -= 1) {
                    if (uidFromUrl(chain[index] && chain[index].url, baseHref)
                        && ((chain[index].children || []).length > 0 || index === 0)) {
                        moduleNode = chain[index];
                        break;
                    }
                }
                if (!moduleNode) {
                    for (var fallbackIndex = chain.length - 1; fallbackIndex >= 0; fallbackIndex -= 1) {
                        if (uidFromUrl(chain[fallbackIndex] && chain[fallbackIndex].url, baseHref)) {
                            moduleNode = chain[fallbackIndex];
                            break;
                        }
                    }
                }
                if (item && item.url) {
                    var parsed = parseAdminUrl(item.url, baseHref || 'http://localhost/Admin/Index');
                    if (parsed && parsed.hijack) {
                        var moduleUid = uidFromUrl(moduleNode && moduleNode.url, baseHref) || uidFromUrl(item.url, baseHref);
                        var moduleName = item.moduleName || (moduleNode && moduleNode.menuName ? moduleNode.menuName : '');
                        var parentItems = chain.slice(0, -1);
                        var moduleIndex = moduleNode ? parentItems.indexOf(moduleNode) : -1;
                        var menuPath = parentItems.slice(moduleIndex >= 0 ? moduleIndex + 1 : 0)
                            .filter(function (parentItem) {
                                if (!parentItem) return false;
                                var menuId = String(parentItem.id || '').trim();
                                var builtInMenuId = menuId.slice(menuId.lastIndexOf('-') + 1);
                                var menuName = String(parentItem.menuName || '').trim();
                                return builtInMenuId !== '2' && menuName !== '扩展模块';
                            })
                            .map(function (parentItem) { return parentItem.menuName || ''; })
                            .filter(function (name) { return !!name; });
                        if (moduleName) {
                            menuPath.unshift(moduleName);
                        }
                        byUrl[parsed.id] = {
                            item: item,
                            moduleName: moduleName,
                            moduleUid: item.moduleUid || moduleUid,
                            moduleLinks: moduleNode ? collectModuleLinks(moduleNode, baseHref) : [],
                            menuPath: menuPath
                        };
                    }
                }
                visit(item && item.children, chain);
            });
        }
        visit(menuList, []);
        return byUrl;
    }

    function applyMenuTitles(state, menuList, baseHref) {
        var current = cloneState(state);
        var byUrl = buildMenuIndex(menuList, baseHref);
        current.tabs.forEach(function (tab) {
            var metadata = byUrl[tab.id];
            if (!metadata) {
                return;
            }
            var item = metadata.item;
            if (item.menuName && !tab.isShell) {
                tab.title = item.menuName;
                tab.titleSource = 'menu';
            }
            if (item.id !== undefined && item.id !== null) {
                tab.menuIndex = String(item.id);
            }
            if (!tab.isShell && metadata.moduleName) {
                tab.moduleName = metadata.moduleName;
                tab.moduleUid = metadata.moduleUid;
                tab.moduleLinks = cloneModuleLinks(metadata.moduleLinks);
                tab.accentColor = accentColorFromUid(metadata.moduleUid);
            }
            tab.menuPath = cloneMenuPath(metadata.menuPath);
        });
        var active = null;
        current.tabs.forEach(function (tab) {
            if (tab.id === current.activeId) {
                active = tab;
            }
        });
        return { state: current, activeTab: active };
    }

    function tabPath(tab) {
        var source = tab && (tab.address || tab.url);
        if (!source) {
            return '';
        }
        var parsed = parseAdminUrl(source, 'http://localhost' + source);
        return parsed && parsed.path ? parsed.path : '';
    }

    function shellPageHash(tab) {
        if (!tab || tab.isShell) {
            return '';
        }
        var url = String(tab.address || tab.url || '');
        if (url.charAt(0) !== '/') {
            return '';
        }
        return '#' + url;
    }


    function rememberTabAddress(state, liveHref, baseHref) {
        var parsed = parseAdminUrl(liveHref, baseHref || liveHref);
        var current = cloneState(state || { enabled: true, shellId: '', activeId: '', tabs: [] });
        if (!parsed || !parsed.hijack) {
            return { state: current, changed: false, tab: null };
        }
        var target = null;
        current.tabs.forEach(function (tab) {
            if (tab.id === parsed.id) {
                target = tab;
            }
        });
        if (!target) {
            var samePath = [];
            current.tabs.forEach(function (tab) {
                if (!tab.isShell && tabPath(tab).toLowerCase() === parsed.path.toLowerCase()) {
                    samePath.push(tab);
                }
            });
            if (samePath.length === 1) {
                target = samePath[0];
            }
        }
        if (!target || target.isShell || (target.address || target.url) === parsed.url) {
            return { state: current, changed: false, tab: target };
        }
        target.address = parsed.url;
        return { state: current, changed: true, tab: target };
    }

    function updateTabPageTitle(state, id, pageTitle, force) {
        var current = cloneState(state);
        var title = String(pageTitle || '').replace(/\s+/g, ' ').trim();
        if (!title) {
            return { state: current, changed: false, tab: null };
        }

        var target = null;
        current.tabs.forEach(function (tab) {
            if (tab.id === id) {
                target = tab;
            }
        });
        if (!target || target.isShell || (!force && target.titleSource === 'menu') || target.title === title) {
            return { state: current, changed: false, tab: target };
        }

        target.title = title;
        target.titleSource = 'page';
        return { state: current, changed: true, tab: target };
    }

    function returnToSource(state, id, baseHref) {
        var current = cloneState(state);
        var target = current.tabs.find(function (tab) { return tab.id === id; });
        if (!target || !target.sourceTabUrl) {
            return { state: current, handled: false, tab: target };
        }

        var source = current.tabs.find(function (tab) {
            return tab.id === target.sourceTabId;
        });
        if (source) {
            return {
                state: activateTab(current, source.id),
                handled: true,
                tab: source
            };
        }

        var reopened = openTab(
            current,
            target.sourceTabUrl,
            target.sourceTabTitle,
            target.sourceTabMenuIndex,
            Date.now(),
            baseHref || 'http://localhost/Admin/Index');
        return {
            state: reopened.state,
            handled: reopened.handled,
            tab: reopened.tab
        };
    }

    function shellAddress(tab) {
        return '/Admin/Index?ncfShell=1' + shellPageHash(tab);
    }


    function pageUrlFromLocationHash(hash) {
        var value = String(hash || '');
        if (value.charAt(0) === '#') {
            value = value.slice(1);
        }
        if (!value) {
            return '';
        }
        try {
            value = decodeURIComponent(value);
        } catch (error) {
            console.debug('[NCF][AdminTabs] 锚点无法解码', error && error.message);
        }
        if (value.charAt(0) !== '/') {
            return '';
        }
        var path = value.split('?')[0].split('#')[0];
        if (!/^\/admin(\/|$)/i.test(path) || /^\/admin\/login(\/|$)/i.test(path)) {
            return '';
        }
        return value;
    }

    function syncShellLocation(state) {
        if (!root.history || !root.location || typeof root.history.replaceState !== 'function') {
            return;
        }
        var active = null;
        (state && state.tabs || []).forEach(function (tab) {
            if (tab.id === state.activeId) {
                active = tab;
            }
        });
        var next = root.location.pathname + '?ncfShell=1' + shellPageHash(active);
        var current = root.location.pathname + root.location.search + root.location.hash;
        if (next === current) {
            return;
        }
        root.history.replaceState(root.history.state, '', next);
        console.debug('[NCF][AdminTabs] 页面锚点', shellPageHash(active) || '(首页)');
    }

    function readStorage() {
        try {
            var parsed = JSON.parse(root.sessionStorage.getItem(STORAGE_KEY) || '');
            return {
                activeId: parsed && parsed.activeId || '',
                splitLeftId: parsed && parsed.splitLeftId || '',
                splitRightId: parsed && parsed.splitRightId || '',
                splitPinnedId: parsed && parsed.splitPinnedId || '',
                splitActive: !!(parsed && parsed.splitActive),
                splitRatio: normalizeSplitRatio(parsed && parsed.splitRatio),
                splitGroups: cloneSplitGroups(parsed && parsed.splitGroups, parsed),
                tabs: parsed && Array.isArray(parsed.tabs) ? parsed.tabs : []
            };
        } catch (error) {
            return {
                activeId: '',
                splitLeftId: '',
                splitRightId: '',
                splitPinnedId: '',
                splitActive: false,
                splitRatio: 50,
                splitGroups: [],
                tabs: []
            };
        }
    }

    function writeStorage(state) {
        try {
            saveActiveSplit(state);
            root.sessionStorage.setItem(STORAGE_KEY, JSON.stringify({
                activeId: state.activeId,
                splitLeftId: state.splitLeftId || '',
                splitRightId: state.splitRightId || '',
                splitPinnedId: state.splitPinnedId || '',
                splitActive: !!state.splitActive,
                splitRatio: normalizeSplitRatio(state.splitRatio),
                splitGroups: cloneSplitGroups(state.splitGroups),
                tabs: (state.tabs || []).map(function (tab) {
                    return {
                        id: tab.id,
                        url: tab.url,
                        address: tab.address || tab.url,
                        title: tab.title,
                        menuIndex: tab.menuIndex,
                        moduleName: tab.moduleName || '',
                        moduleUid: tab.moduleUid || '',
                        moduleLinks: cloneModuleLinks(tab.moduleLinks),
                        menuPath: cloneMenuPath(tab.menuPath),
                        accentColor: tab.accentColor || '#c0c4cc',
                        titleSource: tab.titleSource || 'path',
                        sourceTabId: tab.sourceTabId || '',
                        sourceTabUrl: tab.sourceTabUrl || '',
                        sourceTabTitle: tab.sourceTabTitle || '',
                        sourceTabMenuIndex: tab.sourceTabMenuIndex || null,
                        sourceTabModuleName: tab.sourceTabModuleName || '',
                        pinned: !!tab.pinned,
                        openedAt: tab.openedAt
                    };
                })
            }));
        } catch (error) {
            console.debug('[NCF][AdminTabs] 会话存储不可用', error && error.message);
        }
    }

    function commitTabs(next) {
        if (!root.Store || !root.Store.state || !root.Store.state.adminTabs) {
            return;
        }
        var current = root.Store.state.adminTabs;
        current.enabled = !!next.enabled;
        current.shellId = next.shellId || '';
        current.activeId = next.activeId || '';
        current.maximized = !!next.maximized;
        current.maximizedTabId = next.maximizedTabId || '';
        current.splitLeftId = next.splitLeftId || '';
        current.splitRightId = next.splitRightId || '';
        current.splitPinnedId = next.splitPinnedId || '';
        current.splitActive = !!next.splitActive;
        current.splitRatio = normalizeSplitRatio(next.splitRatio);
        current.splitGroups.splice(0, current.splitGroups.length);
        cloneSplitGroups(next.splitGroups).forEach(function (group) {
            current.splitGroups.push(group);
        });
        var ordered = [];
        (next.tabs || []).forEach(function (tab) {
            var found = null;
            current.tabs.forEach(function (item) {
                if (item.id === tab.id) {
                    found = item;
                }
            });
            if (!found) {
                ordered.push({
                    id: tab.id,
                    url: tab.url,
                    address: tab.address || tab.url,
                    frameUrl: tab.frameUrl,
                    title: tab.title,
                    menuIndex: tab.menuIndex || null,
                    moduleName: tab.moduleName || '',
                    moduleUid: tab.moduleUid || '',
                    moduleLinks: cloneModuleLinks(tab.moduleLinks),
                    menuPath: cloneMenuPath(tab.menuPath),
                    accentColor: tab.accentColor || accentColorFromUid(tab.moduleUid),
                    titleSource: tab.titleSource || 'path',
                    sourceTabId: tab.sourceTabId || '',
                    sourceTabUrl: tab.sourceTabUrl || '',
                    sourceTabTitle: tab.sourceTabTitle || '',
                    sourceTabMenuIndex: tab.sourceTabMenuIndex || null,
                    sourceTabModuleName: tab.sourceTabModuleName || '',
                    isShell: !!tab.isShell,
                    pinned: !!tab.pinned,
                    loaded: !!tab.loaded,
                    openedAt: tab.openedAt || 0
                });
                return;
            }
            found.url = tab.url;
            found.address = tab.address || found.address || tab.url;
            found.frameUrl = tab.frameUrl;
            found.title = tab.title;
            found.menuIndex = tab.menuIndex || null;
            found.moduleName = tab.moduleName || '';
            found.moduleUid = tab.moduleUid || '';
            found.moduleLinks = cloneModuleLinks(tab.moduleLinks);
            found.menuPath = cloneMenuPath(tab.menuPath);
            found.accentColor = tab.accentColor || accentColorFromUid(tab.moduleUid);
            found.titleSource = tab.titleSource || 'path';
            found.sourceTabId = tab.sourceTabId || '';
            found.sourceTabUrl = tab.sourceTabUrl || '';
            found.sourceTabTitle = tab.sourceTabTitle || '';
            found.sourceTabMenuIndex = tab.sourceTabMenuIndex || null;
            found.sourceTabModuleName = tab.sourceTabModuleName || '';
            found.isShell = !!tab.isShell;
            found.pinned = !!tab.pinned;
            found.loaded = !!found.loaded || !!tab.loaded;
            found.openedAt = tab.openedAt || found.openedAt || 0;
            ordered.push(found);
        });
        current.tabs.splice(0, current.tabs.length);
        ordered.forEach(function (tab) {
            current.tabs.push(tab);
        });
    }

    function snapshot() {
        var current = root.Store.state.adminTabs;
        return cloneState(current);
    }

    function highlightMenu(menuIndex) {
        if (menuIndex === undefined || menuIndex === null || menuIndex === '') {
            return;
        }
        var key = String(menuIndex);
        try {
            root.sessionStorage.setItem('activeMenu', key);
        } catch (error) {
            console.debug('[NCF][AdminTabs] 无法记录当前菜单', error && error.message);
        }
        if (root.Store && root.Store.state && root.Store.state.navMenu) {
            root.Store.state.navMenu.activeMenu = key;
        }
        var nodes = root.document ? root.document.querySelectorAll('.el-aside-index .el-menu') : [];
        for (var i = 0; i < nodes.length; i++) {
            if (nodes[i].__vue__ && nodes[i].__vue__.activeIndex !== undefined) {
                nodes[i].__vue__.activeIndex = key;
            }
        }
    }

    function tabScrollState(scrollLeft, scrollWidth, clientWidth) {
        var max = Math.max(0, Number(scrollWidth) - Number(clientWidth));
        var left = Number(scrollLeft) || 0;
        return {
            canScrollLeft: left > 2,
            canScrollRight: max - left > 2
        };
    }

    function updateTabScrollState() {
        if (!root.document || !root.Store || !root.Store.state || !root.Store.state.adminTabs) {
            return;
        }
        var scroller = root.document.querySelector('.admin-page-tabs-scroller');
        var next = scroller
            ? tabScrollState(scroller.scrollLeft, scroller.scrollWidth, scroller.clientWidth)
            : { canScrollLeft: false, canScrollRight: false };
        root.Store.state.adminTabs.canScrollLeft = next.canScrollLeft;
        root.Store.state.adminTabs.canScrollRight = next.canScrollRight;
    }

    function bindTabScroller() {
        if (!root.document || root.document._ncfAdminTabScrollerBound) {
            updateTabScrollState();
            return;
        }
        var scroller = root.document.querySelector('.admin-page-tabs-scroller');
        if (!scroller) {
            return;
        }
        root.document._ncfAdminTabScrollerBound = true;
        scroller.addEventListener('scroll', updateTabScrollState, { passive: true });
        scroller.addEventListener('wheel', function (event) {
            if (scroller.scrollWidth <= scroller.clientWidth + 2) {
                return;
            }
            var delta = Math.abs(event.deltaX) > Math.abs(event.deltaY) ? event.deltaX : event.deltaY;
            if (!delta) {
                return;
            }
            scroller.scrollLeft += delta;
            event.preventDefault();
        }, { passive: false });
        root.addEventListener('resize', updateTabScrollState);
        if (typeof root.ResizeObserver === 'function') {
            var observer = new root.ResizeObserver(updateTabScrollState);
            observer.observe(scroller);
        }
        updateTabScrollState();
        console.debug('[NCF][AdminTabs] 标签滚动已就绪');
    }

    function scrollActiveTabIntoView() {
        if (!root.Vue || !root.document) {
            return;
        }
        root.Vue.nextTick(function () {
            bindTabScroller();
            var scroller = root.document.querySelector('.admin-page-tabs-scroller');
            var active = root.document.querySelector('.admin-page-tab.is-active');
            if (scroller && active && active.closest('.admin-page-tabs-scroller')) {
                var left = active.offsetLeft;
                var right = left + active.offsetWidth;
                if (left < scroller.scrollLeft) {
                    scroller.scrollLeft = Math.max(0, left - 8);
                } else if (right > scroller.scrollLeft + scroller.clientWidth) {
                    scroller.scrollLeft = right - scroller.clientWidth + 8;
                }
            }
            updateTabScrollState();
        });
    }

    function scrollAdminTabs(direction) {
        if (!root.document) {
            return;
        }
        var scroller = root.document.querySelector('.admin-page-tabs-scroller');
        if (!scroller) {
            return;
        }
        var amount = Math.max(160, Math.round(scroller.clientWidth * 0.7));
        var left = scroller.scrollLeft + (direction < 0 ? -amount : amount);
        if (scroller.scrollBy) {
            scroller.scrollBy({ left: direction < 0 ? -amount : amount, behavior: 'smooth' });
        } else {
            scroller.scrollLeft = left;
        }
        console.debug('[NCF][AdminTabs] 滚动标签', direction < 0 ? 'left' : 'right');
    }

    function syncDocumentTitle(state) {
        if (!root.document) {
            return;
        }
        var active = null;
        (state.tabs || []).forEach(function (tab) {
            if (tab.id === state.activeId) {
                active = tab;
            }
        });
        if (active && active.title) {
            root.document.title = active.title;
        }
    }

    function publish(next, reason) {
        var resolved = resolveModuleNames(next, root.location && root.location.href);
        next = resolved.state;
        commitTabs(next);
        writeStorage(next);
        syncDocumentTitle(next);
        var active = null;
        (next.tabs || []).forEach(function (tab) {
            if (tab.id === next.activeId) {
                active = tab;
            }
        });
        if (active) {
            highlightMenu(active.menuIndex);
        }
        scrollActiveTabIntoView();
        syncShellLocation(next);
        if (typeof root.dispatchEvent === 'function' && typeof root.CustomEvent === 'function') {
            root.dispatchEvent(new root.CustomEvent('ncf-admin-tabs-changed', { detail: next }));
        }
        console.debug('[NCF][AdminTabs]', reason, active && active.url, 'tabs', (next.tabs || []).length);
        return active;
    }

    function installFrameLocationMirror() {
        if (!root.history || root.top === root || root.history._ncfTabMirror) {
            return;
        }
        root.history._ncfTabMirror = true;
        var replaceState = root.history.replaceState.bind(root.history);
        var pushState = root.history.pushState.bind(root.history);
        function reportFrameLocation() {
            try {
                if (root.parent && root.parent !== root && typeof root.parent.ncfReportAdminTabLocation === 'function') {
                    root.parent.ncfReportAdminTabLocation(root.location.href);
                }
            } catch (error) {
                console.debug('[NCF][AdminTabs] 无法同步 iframe 地址', error && error.message);
            }
        }
        root.history.replaceState = function () {
            var result = replaceState.apply(root.history, arguments);
            reportFrameLocation();
            return result;
        };
        root.history.pushState = function () {
            var result = pushState.apply(root.history, arguments);
            reportFrameLocation();
            return result;
        };
        root.addEventListener('hashchange', reportFrameLocation);
    }

    function notificationOptions(value, type) {
        var options = value && typeof value === 'object'
            ? Object.assign({}, value)
            : { message: value == null ? '' : String(value) };
        if (type) {
            options.type = type;
        }
        return options;
    }

    function findNotificationBridge(root, name) {
        var current = root && root.parent;
        var visited = [];
        while (current && current !== root && visited.indexOf(current) < 0) {
            visited.push(current);
            try {
                if (typeof current[name] === 'function') {
                    return current[name];
                }
                current = current.parent;
            } catch (error) {
                return null;
            }
        }
        return null;
    }

    function createNotificationForwarder(root, fallback, bridgeName) {
        if (typeof fallback !== 'function') {
            return fallback;
        }
        function forward(value) {
            var bridge = findNotificationBridge(root, bridgeName);
            if (bridge) {
                try {
                    return bridge(notificationOptions(value));
                } catch (error) {
                    console.debug('[NCF][AdminTabs] 转发顶部通知失败', error && error.message);
                }
            }
            return fallback.apply(root, arguments);
        }
        ['success', 'warning', 'info', 'error'].forEach(function (type) {
            forward[type] = function (value) {
                var bridge = findNotificationBridge(root, bridgeName);
                if (bridge) {
                    try {
                        return bridge(notificationOptions(value, type));
                    } catch (error) {
                        console.debug('[NCF][AdminTabs] 转发顶部通知失败', error && error.message);
                    }
                }
                return typeof fallback[type] === 'function'
                    ? fallback[type](value)
                    : fallback(notificationOptions(value, type));
            };
        });
        forward.close = typeof fallback.close === 'function' ? fallback.close.bind(fallback) : function () {};
        forward.closeAll = typeof fallback.closeAll === 'function' ? fallback.closeAll.bind(fallback) : function () {};
        return forward;
    }

    function installPageNotificationBridge(root) {
        if (!root.Vue || !root.parent || root.parent === root ||
            (root.document && root.document.__ncfNotificationBridgeInstalled)) {
            return;
        }
        if (root.document) {
            root.document.__ncfNotificationBridgeInstalled = true;
        }
        if (root.Vue.prototype.$message) {
            root.Vue.prototype.$message = createNotificationForwarder(
                root, root.Vue.prototype.$message, 'ncfShowAdminMessage');
        }
        if (root.Vue.prototype.$notify) {
            root.Vue.prototype.$notify = createNotificationForwarder(
                root, root.Vue.prototype.$notify, 'ncfShowAdminNotification');
        }
        if (root.ELEMENT) {
            if (root.ELEMENT.Message) {
                root.ELEMENT.Message = createNotificationForwarder(
                    root, root.ELEMENT.Message, 'ncfShowAdminMessage');
            }
            if (root.ELEMENT.Notification) {
                root.ELEMENT.Notification = createNotificationForwarder(
                    root, root.ELEMENT.Notification, 'ncfShowAdminNotification');
            }
        }
    }

    function installShellNotificationBridge(root) {
        if (root.__ncfShellNotificationBridgeInstalled) {
            return;
        }
        root.__ncfShellNotificationBridgeInstalled = true;
        root.ncfShowAdminMessage = function (options) {
            if (typeof root.app !== 'undefined' && root.app && typeof root.app.$message === 'function') {
                return root.app.$message(options);
            }
            if (root.ELEMENT && typeof root.ELEMENT.Message === 'function') {
                return root.ELEMENT.Message(options);
            }
            return null;
        };
        root.ncfShowAdminNotification = function (options) {
            if (typeof root.app !== 'undefined' && root.app && typeof root.app.$notify === 'function') {
                return root.app.$notify(options);
            }
            if (root.ELEMENT && typeof root.ELEMENT.Notification === 'function') {
                return root.ELEMENT.Notification(options);
            }
            return null;
        };
    }

    function installPageBridge() {
        installPageNotificationBridge(root);
        root.ncfOpenAdminPage = function (url, title, menuIndex) {
            try {
                if (root.parent && root.parent !== root && typeof root.parent.ncfOpenAdminPage === 'function') {
                    return root.parent.ncfOpenAdminPage(url, title, menuIndex);
                }
            } catch (error) {
                console.debug('[NCF][AdminTabs] 无法通知外壳打开标签', error && error.message);
            }
            return false;
        };
        root.ncfSetAdminPageTitle = function (title) {
            try {
                if (root.parent && root.parent !== root &&
                    typeof root.parent.ncfReportAdminTabTitle === 'function') {
                    root.parent.ncfReportAdminTabTitle(root.location.href, title);
                    return true;
                }
            } catch (error) {
                console.debug('[NCF][AdminTabs] 无法同步页面标题', error && error.message);
            }
            return false;
        };
        root.ncfReturnToAdminPageSource = function () {
            try {
                if (root.parent && root.parent !== root &&
                    typeof root.parent.ncfReturnCurrentAdminTabToSource === 'function') {
                    return root.parent.ncfReturnCurrentAdminTabToSource();
                }
            } catch (error) {
                console.debug('[NCF][AdminTabs] 无法返回来源标签', error && error.message);
            }
            return false;
        };

        if (!root.document || root.top === root) {
            return;
        }
        installFrameLocationMirror();
        root.document.addEventListener('click', function (event) {
            if (event.defaultPrevented || event.button !== 0) {
                return;
            }
            if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
                return;
            }
            var target = event.target;
            var anchor = target && target.closest ? target.closest('a[href]') : null;
            if (!anchor || anchor.hasAttribute('download') || (anchor.target && anchor.target !== '_self')) {
                return;
            }
            var href = anchor.href || anchor.getAttribute('href');
            var parentWindow = root.parent;
            if (!parentWindow || typeof parentWindow.ncfOpenAdminPage !== 'function') {
                return;
            }
            var label = (anchor.getAttribute('data-ncf-tab-title') || anchor.textContent || '').replace(/\s+/g, ' ').trim();
            if (parentWindow.ncfOpenAdminPage(href, label)) {
                event.preventDefault();
                console.debug('[NCF][AdminTabs] 页面在后台标签中打开', href);
            }
        }, true);
    }

    function installShell(locationHref) {
        installShellNotificationBridge(root);
        var currentUrl = new URL(locationHref);
        var stored = readStorage();
        var hashPage = pageUrlFromLocationHash(currentUrl.hash);
        var initial = createInitialState({
            shellHref: locationHref,
            storedTabs: stored.tabs,
            activeId: stored.activeId,
            splitLeftId: stored.splitLeftId,
            splitRightId: stored.splitRightId,
            splitPinnedId: stored.splitPinnedId,
            splitActive: stored.splitActive,
            splitRatio: stored.splitRatio,
            splitGroups: stored.splitGroups,
            openUrl: currentUrl.searchParams.get('ncfOpen') || hashPage,
            homeTitle: textOf('home', '首页'),
            untitledTitle: textOf('untitled', '未命名页面'),
            now: Date.now()
        });
        publish(initial, 'ready');

        root.addEventListener('hashchange', function () {
            var pageUrl = pageUrlFromLocationHash(root.location.hash);
            var current = snapshot();
            if (!current.enabled) {
                return;
            }
            if (!pageUrl) {
                if (current.activeId !== current.shellId) {
                    publish(activateTab(current, current.shellId), 'hash-home');
                }
                return;
            }
            var followed = rememberTabAddress(current, pageUrl, root.location.href);
            if (followed.tab) {
                var parsed = parseAdminUrl(pageUrl, root.location.href);
                var frameChanged = !!(parsed && !followed.tab.isShell && followed.tab.frameUrl !== parsed.frameUrl);
                if (frameChanged) {
                    followed.tab.frameUrl = parsed.frameUrl;
                }
                if (!followed.changed && !frameChanged && followed.state.activeId === followed.tab.id) {
                    return;
                }
                var next = followed.state;
                if (next.activeId !== followed.tab.id) {
                    next = activateTab(next, followed.tab.id);
                }
                publish(next, 'hash');
                return;
            }
            var result = openTab(current, pageUrl, '', null, Date.now(), root.location.href);
            if (result.handled) {
                publish(result.state, 'hash');
            }
        });

        root.ncfReportAdminTabLocation = function (liveHref) {
            var current = snapshot();
            if (!current.enabled) {
                return;
            }
            var followed = rememberTabAddress(current, liveHref, liveHref);
            if (!followed.changed) {
                return;
            }
            publish(followed.state, 'iframe-url');
        };

        root.ncfReportAdminTabTitle = function (liveHref, title) {
            var current = snapshot();
            if (!current.enabled) {
                return;
            }
            var followed = rememberTabAddress(current, liveHref, liveHref);
            if (!followed.tab) {
                return;
            }
            var updated = updateTabPageTitle(followed.state, followed.tab.id, title, true);
            if (updated.changed || followed.changed) {
                publish(updated.state, 'iframe-title');
            }
        };

        root.ncfHasAdminTab = function (url) {
            var parsed = parseAdminUrl(url, root.location.href);
            if (!parsed || !parsed.hijack) {
                return false;
            }
            return snapshot().tabs.some(function (tab) {
                return tab.id === parsed.id;
            });
        };

        root.ncfOpenAdminPage = function (url, title, menuIndex) {
            var result = openTab(snapshot(), url, title, menuIndex, Date.now(), root.location.href);
            if (!result.handled) {
                console.debug('[NCF][AdminTabs] 交给浏览器打开', url);
                return false;
            }
            var menuList = root.Store && root.Store.state && root.Store.state.navMenu
                ? root.Store.state.navMenu.navMenuList
                : null;
            if (Array.isArray(menuList) && menuList.length) {
                var applied = applyMenuTitles(result.state, menuList, root.location.href);
                result.state = applied.state;
                result.tab = applied.activeTab;
            }
            publish(result.state, 'open');
            return true;
        };

        root.ncfActivateAdminTab = function (id) {
            publish(activateTab(snapshot(), id), 'activate');
        };

        root.ncfCanSplitAdminTab = function (id) {
            var current = snapshot();
            return current.tabs.some(function (tab) {
                return !tab.isShell && tab.id !== id;
            });
        };

        root.ncfToggleAdminTabSplit = function (id) {
            var current = snapshot();
            var result = splitTabs(current, id);
            root.ncfCloseAdminTabContextMenu();
            if (!result.changed) {
                return false;
            }
            publish(result.state, 'split');
            return true;
        };

        root.ncfToggleAdminTabSplitPinned = function (id) {
            var result = toggleSplitPinned(snapshot(), id);
            root.ncfCloseAdminTabContextMenu();
            if (!result.changed) {
                return false;
            }
            publish(result.state, result.pinned ? 'split-pin' : 'split-unpin');
            return true;
        };

        root.ncfDissolveAdminTabSplit = function (id) {
            var current = snapshot();
            if (!splitGroupForTab(current, id)) {
                return false;
            }
            publish(exitSplit(current, id), 'unsplit');
            return true;
        };

        root.ncfReorderAdminTab = function (sourceId, targetId, after) {
            var current = snapshot();
            var next = reorderTab(current, sourceId, targetId, after);
            if (next.tabs.every(function (tab, index) {
                return tab.id === current.tabs[index].id;
            })) {
                return false;
            }
            publish(next, 'reorder');
            return true;
        };

        root.ncfStartAdminTabSplitResize = function (event) {
            var current = snapshot();
            if (!event || !current.splitLeftId || !current.splitRightId) {
                return;
            }
            event.preventDefault();
            var area = event.currentTarget.closest('.admin-content');
            if (!area) {
                return;
            }
            var rect = area.getBoundingClientRect();
            if (!rect.width) {
                return;
            }
            var pointerId = event.pointerId;
            var divider = event.currentTarget;
            if (pointerId !== undefined && divider.setPointerCapture) {
                divider.setPointerCapture(pointerId);
            }
            function resize(moveEvent) {
                if (pointerId !== undefined && moveEvent.pointerId !== pointerId) {
                    return;
                }
                var ratio = (moveEvent.clientX - rect.left) / rect.width * 100;
                setSplitRatio(root.Store.state.adminTabs, ratio);
            }
            function finish(endEvent) {
                if (pointerId !== undefined && endEvent.pointerId !== pointerId) {
                    return;
                }
                divider.removeEventListener('pointermove', resize);
                divider.removeEventListener('pointerup', finish);
                divider.removeEventListener('pointercancel', finish);
                if (pointerId !== undefined && divider.hasPointerCapture &&
                    divider.hasPointerCapture(pointerId)) {
                    divider.releasePointerCapture(pointerId);
                }
                root.document.documentElement.classList.remove('ncf-admin-tab-split-resizing');
                writeStorage(snapshot());
            }
            root.document.documentElement.classList.add('ncf-admin-tab-split-resizing');
            divider.addEventListener('pointermove', resize);
            divider.addEventListener('pointerup', finish);
            divider.addEventListener('pointercancel', finish);
        };

        root.ncfNudgeAdminTabSplit = function (event) {
            if (!event || (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight')) {
                return;
            }
            var tabsState = root.Store.state.adminTabs;
            setSplitRatio(tabsState,
                tabsState.splitRatio + (event.key === 'ArrowLeft' ? -2 : 2));
            writeStorage(snapshot());
        };

        root.ncfRefreshAdminTab = function (id) {
            var tabId = String(id || '');
            if (!tabId) {
                return false;
            }
            var current = snapshot();
            if (tabId === current.shellId) {
                if (!root.location || typeof root.location.reload !== 'function') {
                    console.error('[NCF][AdminTabs] Admin shell is unavailable:', tabId);
                    return false;
                }
                root.location.reload();
                return true;
            }
            var frames = root.document.querySelectorAll('.admin-tab-frame');
            var frame = Array.from(frames).find(function (item) {
                return item.getAttribute('data-tab-id') === tabId;
            });
            if (!frame || !frame.contentWindow) {
                console.error('[NCF][AdminTabs] Iframe is unavailable:', tabId);
                return false;
            }
            frame.contentWindow.location.reload();
            return true;
        };

        root.ncfRefreshActiveAdminTab = function () {
            return root.ncfRefreshAdminTab(snapshot().activeId);
        };

        root.ncfReturnAdminTabToSource = function (id) {
            var result = returnToSource(snapshot(), id, root.location.href);
            if (!result.handled) {
                return false;
            }
            publish(result.state, 'source');
            return true;
        };
        root.ncfReturnCurrentAdminTabToSource = function () {
            return root.ncfReturnAdminTabToSource(snapshot().activeId);
        };

        root.ncfScrollAdminTabs = scrollAdminTabs;

        function setContextMenuLayer(visible) {
            if (root.document && root.document.body && root.document.body.classList) {
                root.document.body.classList.toggle('ncf-admin-tab-context-open', !!visible);
            }
        }

        root.ncfCloseAdminTabContextMenu = function () {
            var contextMenu = root.Store.state.adminTabs.contextMenu;
            contextMenu.visible = false;
            contextMenu.tabId = '';
            setContextMenuLayer(false);
        };

        root.ncfOpenAdminTabContextMenu = function (id, event) {
            var target = snapshot().tabs.find(function (tab) { return tab.id === id; });
            if (!target || !event) {
                return;
            }
            var contextMenu = root.Store.state.adminTabs.contextMenu;
            var viewportWidth = root.innerWidth || (root.document.documentElement &&
                root.document.documentElement.clientWidth) || 1024;
            var viewportHeight = root.innerHeight || (root.document.documentElement &&
                root.document.documentElement.clientHeight) || 768;
            contextMenu.x = Math.max(8, Math.min(event.clientX || 0, viewportWidth - 220));
            contextMenu.y = Math.max(8, Math.min(event.clientY || 0, viewportHeight - 150));
            contextMenu.tabId = id;
            contextMenu.visible = true;
            setContextMenuLayer(true);
        };

        root.ncfCloseAdminTab = function (id) {
            var next = closeTab(snapshot(), id);
            if (next.activeId === snapshot().activeId && next.tabs.length === snapshot().tabs.length) {
                return;
            }
            root.ncfCloseAdminTabContextMenu();
            publish(next, 'close');
        };

        root.ncfCanCloseOtherAdminTabs = function (id) {
            var current = snapshot();
            return current.tabs.some(function (tab) {
                return !tab.isShell && !tab.pinned && tab.id !== id;
            });
        };

        root.ncfCloseOtherAdminTabs = function (id) {
            var current = snapshot();
            var next = closeOtherTabs(current, id);
            if (next.tabs.length === current.tabs.length && next.activeId === current.activeId) {
                root.ncfCloseAdminTabContextMenu();
                return;
            }
            root.ncfCloseAdminTabContextMenu();
            publish(next, 'close-others');
        };

        root.ncfToggleAdminTabPinned = function (id) {
            var result = toggleTabPinned(snapshot(), id);
            root.ncfCloseAdminTabContextMenu();
            if (result.limitReached) {
                var message = textOf('maxPinned', '最多只能固定 3 个标签');
                if (typeof root.ncfShowAdminMessage === 'function') {
                    root.ncfShowAdminMessage({ type: 'warning', message: message });
                } else {
                    console.warn('[NCF][AdminTabs] ' + message);
                }
                return false;
            }
            if (!result.changed) {
                return false;
            }
            publish(result.state, result.pinned ? 'pin' : 'unpin');
            return true;
        };

        root.ncfToggleAdminTabMaximized = function (id) {
            var current = snapshot();
            var next = toggleTabMaximized(current, id);
            if (next.maximized === current.maximized &&
                next.maximizedTabId === current.maximizedTabId &&
                next.activeId === current.activeId) {
                return false;
            }
            root.ncfCloseAdminTabContextMenu();
            publish(next, next.maximized ? 'maximize' : 'restore');
            return true;
        };

        root.ncfSyncAdminTabsWithMenu = function (menuList) {
            var applied = applyMenuTitles(snapshot(), menuList, root.location.href);
            publish(applied.state, 'menu');
        };

        root.ncfCloseAdminTabContextMenu();
        root.document.addEventListener('click', function (event) {
            var target = event.target;
            if (target && target.closest && target.closest('.admin-page-tab-context-menu')) {
                return;
            }
            root.ncfCloseAdminTabContextMenu();
        });
        root.document.addEventListener('contextmenu', function (event) {
            var target = event.target;
            if (target && target.closest &&
                (target.closest('.admin-page-tab') || target.closest('.admin-page-tab-context-menu'))) {
                return;
            }
            root.ncfCloseAdminTabContextMenu();
        });
        root.document.addEventListener('keydown', function (event) {
            if (event.key === 'Escape') {
                root.ncfCloseAdminTabContextMenu();
            }
        });
        root.addEventListener('resize', root.ncfCloseAdminTabContextMenu);

        root.ncfAdminTabFrameLoad = function (tab, event) {
            var frame = event && event.target;
            var frameWindow = frame && frame.contentWindow;
            if (!frameWindow) {
                return;
            }
            try {
                var path = frameWindow.location && frameWindow.location.pathname || '';
                console.debug('[NCF][AdminTabs] iframe 已加载', tab && tab.url, path);
                if (/^\/admin\/login(\/|$)/i.test(path)) {
                    root.location.href = frameWindow.location.href;
                    return;
                }
                var pageTitle = frameWindow.document && String(frameWindow.document.title || '').trim();
                if (pageTitle) {
                    var titleResult = updateTabPageTitle(snapshot(), tab && tab.id, pageTitle);
                    if (titleResult.changed) {
                        publish(titleResult.state, 'frame-title');
                    }
                }
                if (typeof root.ncfReportAdminTabLocation === 'function') {
                    root.ncfReportAdminTabLocation(frameWindow.location.href);
                }
            } catch (error) {
                console.debug('[NCF][AdminTabs] 无法读取 iframe 地址', error && error.message);
            }
        };

        if (root.document) {
            root.document.addEventListener('click', function (event) {
                if (event.defaultPrevented || event.button !== 0) {
                    return;
                }
                if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
                    return;
                }
                var target = event.target;
                var anchor = target && target.closest ? target.closest('a[href]') : null;
                if (!anchor || anchor.hasAttribute('download')) {
                    return;
                }
                if (anchor.target && anchor.target !== '_self') {
                    return;
                }
                var href = anchor.href || anchor.getAttribute('href');
                var label = (anchor.getAttribute('data-ncf-tab-title') || anchor.textContent || '').replace(/\s+/g, ' ').trim();
                if (root.ncfOpenAdminPage(href, label)) {
                    event.preventDefault();
                }
            }, true);
        }
    }

    // Vue 2 can move keyed children during eviction. Even moving an existing
    // iframe within the same parent destroys its document and unsaved edits.
    function syncAdminFrames(host, binding) {
        var tabs = binding.value;
        var state = root.Store.state.adminTabs;
        var activeId = state.activeId;
        var frames = new Map();
        Array.from(host.children).forEach(function (frame) {
            var id = frame.dataset.tabId;
            if (tabs.some(function (tab) { return tab.id === id; })) {
                frames.set(id, frame);
            } else {
                frame.remove();
            }
        });
        tabs.forEach(function (tab) {
            var frame = frames.get(tab.id);
            if (!frame) {
                frame = host.ownerDocument.createElement('iframe');
                frame.className = 'admin-tab-frame';
                frame.dataset.tabId = tab.id;
                frame.addEventListener('load', function (event) {
                    root.ncfAdminTabFrameLoad(tab, event);
                });
            }
            if (frame.title !== tab.title) frame.title = tab.title;
            var splitLeft = state.splitActive && tab.id === state.splitLeftId;
            var splitRight = state.splitActive && tab.id === state.splitRightId;
            frame.classList.toggle('is-split-left', splitLeft);
            frame.classList.toggle('is-split-right', splitRight);
            frame.style.display = tab.id === activeId || splitLeft || splitRight ? '' : 'none';
            if (frame.getAttribute('src') !== tab.frameUrl) frame.setAttribute('src', tab.frameUrl);
            if (!frame.parentNode) host.appendChild(frame);
        });
    }

    function install() {
        if (!root.document || !root.Vue) {
            return;
        }
        root.Vue.prototype.ncfActivateAdminTab = function (id) {
            if (typeof root.ncfActivateAdminTab === 'function') {
                root.ncfActivateAdminTab(id);
            }
        };
        root.Vue.prototype.ncfCanSplitAdminTab = function (id) {
            return typeof root.ncfCanSplitAdminTab === 'function' && root.ncfCanSplitAdminTab(id);
        };
        root.Vue.prototype.ncfToggleAdminTabSplit = function (id) {
            if (typeof root.ncfToggleAdminTabSplit === 'function') {
                root.ncfToggleAdminTabSplit(id);
            }
        };
        root.Vue.prototype.ncfToggleAdminTabSplitPinned = function (id) {
            if (typeof root.ncfToggleAdminTabSplitPinned === 'function') {
                root.ncfToggleAdminTabSplitPinned(id);
            }
        };
        root.Vue.prototype.ncfDissolveAdminTabSplit = function (id) {
            if (typeof root.ncfDissolveAdminTabSplit === 'function') {
                root.ncfDissolveAdminTabSplit(id);
            }
        };
        root.Vue.prototype.ncfAdminTabAccentSecondaryColor = function (id) {
            var state = snapshot();
            var group = splitGroupForTab(state, id);
            if (!group) return '#c0c4cc';
            var partnerId = group.leftId === id ? group.rightId : group.leftId;
            var partner = state.tabs.find(function (tab) { return tab.id === partnerId; });
            return partner && partner.accentColor || '#c0c4cc';
        };
        root.Vue.prototype.ncfAdminTabAccentColor = function (id) {
            var tab = snapshot().tabs.find(function (item) { return item.id === id; });
            return tab && tab.accentColor || '#667eea';
        };
        root.Vue.prototype.ncfAdminTabSplitGroup = function (id) {
            return splitGroupForTab(snapshot(), id);
        };
        root.Vue.prototype.ncfAdminTabSplitSide = function (id) {
            var group = splitGroupForTab(snapshot(), id);
            return group ? (group.leftId === id ? 'is-split-left' : 'is-split-right') : '';
        };
        root.Vue.prototype.ncfAdminTabSplitMemberActive = function (id) {
            var state = snapshot();
            var group = splitGroupForTab(state, id);
            return !!(state.splitActive && group &&
                group.leftId === state.splitLeftId && group.rightId === state.splitRightId);
        };
        root.Vue.prototype.ncfAdminTabCrumbVisible = function (id) {
            return isTabCrumbVisible(root.Store.state.adminTabs, id);
        };
        root.Vue.prototype.ncfAdminTabSplitPinned = function (id) {
            var group = splitGroupForTab(snapshot(), id);
            return !!(group && group.fixedId === id);
        };
        root.Vue.prototype.ncfAdminTabSplitUnpinLabel = function () {
            return textOf('splitUnpin', '取消固定分栏位置');
        };
        root.Vue.prototype.ncfAdminTabSplitDissolveLabel = function () {
            return textOf('splitDissolve', '解散分栏');
        };
        root.Vue.prototype.ncfStartAdminTabSplitResize = function (event) {
            if (typeof root.ncfStartAdminTabSplitResize === 'function') {
                root.ncfStartAdminTabSplitResize(event);
            }
        };
        root.Vue.prototype.ncfNudgeAdminTabSplit = function (event) {
            if (typeof root.ncfNudgeAdminTabSplit === 'function') {
                root.ncfNudgeAdminTabSplit(event);
            }
        };
        root.Vue.prototype.ncfStartAdminTabDrag = function (id, event) {
            if (!event || !event.dataTransfer) {
                return;
            }
            event.dataTransfer.effectAllowed = 'move';
            event.dataTransfer.setData('text/plain', id);
            event.currentTarget.classList.add('is-dragging');
        };
        root.Vue.prototype.ncfDropAdminTab = function (id, event) {
            if (!event || !event.dataTransfer) {
                return;
            }
            event.preventDefault();
            var sourceId = event.dataTransfer.getData('text/plain');
            var bounds = event.currentTarget.getBoundingClientRect();
            var after = event.clientX > bounds.left + bounds.width / 2;
            if (sourceId && typeof root.ncfReorderAdminTab === 'function') {
                root.ncfReorderAdminTab(sourceId, id, after);
            }
            root.document.querySelectorAll('.admin-page-tab.is-dragging, .admin-page-tab.is-drop-target')
                .forEach(function (item) {
                    item.classList.remove('is-dragging', 'is-drop-target');
                });
        };
        root.Vue.prototype.ncfClearAdminTabDrag = function (event) {
            if (event && event.currentTarget) {
                event.currentTarget.classList.remove('is-dragging');
            }
            if (root.document) {
                root.document.querySelectorAll('.admin-page-tab.is-drop-target').forEach(function (item) {
                    item.classList.remove('is-drop-target');
                });
            }
        };
        root.Vue.prototype.ncfAdminTabDragOver = function (event) {
            if (event) {
                event.preventDefault();
                if (event.currentTarget) {
                    event.currentTarget.classList.add('is-drop-target');
                }
            }
        };
        root.Vue.prototype.ncfRefreshActiveAdminTab = function () {
            if (typeof root.ncfRefreshActiveAdminTab === 'function') {
                root.ncfRefreshActiveAdminTab();
            }
        };
        root.Vue.prototype.ncfReturnAdminTabToSource = function (id) {
            if (typeof root.ncfReturnAdminTabToSource === 'function') {
                root.ncfReturnAdminTabToSource(id);
            }
        };
        root.Vue.prototype.ncfCloseAdminTab = function (id) {
            if (typeof root.ncfCloseAdminTab === 'function') {
                root.ncfCloseAdminTab(id);
            }
        };
        root.Vue.prototype.ncfOpenAdminTabContextMenu = function (id, event) {
            if (typeof root.ncfOpenAdminTabContextMenu === 'function') {
                root.ncfOpenAdminTabContextMenu(id, event);
            }
        };
        root.Vue.prototype.ncfCloseOtherAdminTabs = function (id) {
            if (typeof root.ncfCloseOtherAdminTabs === 'function') {
                root.ncfCloseOtherAdminTabs(id);
            }
        };
        root.Vue.prototype.ncfToggleAdminTabPinned = function (id) {
            if (typeof root.ncfToggleAdminTabPinned === 'function') {
                root.ncfToggleAdminTabPinned(id);
            }
        };
        root.Vue.prototype.ncfToggleAdminTabMaximized = function (id) {
            if (typeof root.ncfToggleAdminTabMaximized === 'function') {
                root.ncfToggleAdminTabMaximized(id);
            }
        };
        root.Vue.prototype.ncfCanCloseOtherAdminTabs = function (id) {
            return typeof root.ncfCanCloseOtherAdminTabs === 'function'
                && root.ncfCanCloseOtherAdminTabs(id);
        };
        root.Vue.prototype.ncfReorderAdminTab = function (sourceId, targetId, after) {
            if (typeof root.ncfReorderAdminTab === 'function') {
                root.ncfReorderAdminTab(sourceId, targetId, after);
            }
        };
        root.Vue.directive('admin-frames', { inserted: syncAdminFrames, update: syncAdminFrames });
        root.Vue.prototype.ncfAuxCloseAdminTab = function (id, event) {
            if (!event || event.button !== 1 || typeof root.ncfCloseAdminTab !== 'function') {
                return;
            }
            event.preventDefault();
            root.ncfCloseAdminTab(id);
        };
        root.Vue.prototype.ncfScrollAdminTabs = function (direction) {
            if (typeof root.ncfScrollAdminTabs === 'function') {
                root.ncfScrollAdminTabs(direction);
            }
        };
        root.Vue.prototype.ncfAdminTabCloseLabel = textOf('close', '关闭');
        root.Vue.prototype.ncfAdminTabRefreshLabel = textOf('refresh', '刷新当前标签');
        root.Vue.prototype.ncfAdminTabBackToSourceLabel = textOf('backToSource', '返回来源');
        root.Vue.prototype.ncfAdminTabCurrentPageLabel = textOf('currentPage', '当前页面');
        root.Vue.prototype.ncfAdminTabScrollLeftLabel = textOf('scrollLeft', '向左查看标签');
        root.Vue.prototype.ncfAdminTabScrollRightLabel = textOf('scrollRight', '向右查看标签');
        root.Vue.prototype.ncfAdminTabCloseOthersLabel = textOf('closeOthers', '除此之外全部关闭');
        root.Vue.prototype.ncfAdminTabPinLabel = textOf('pin', '固定');
        root.Vue.prototype.ncfAdminTabUnpinLabel = textOf('unpin', '取消固定');
        root.Vue.prototype.ncfAdminTabMaxPinnedLabel = textOf('maxPinned', '最多只能固定 3 个标签');
        root.Vue.prototype.ncfAdminTabSplitLabel = textOf('split', '在左右分栏中打开');
        root.Vue.prototype.ncfAdminTabUnsplitLabel = textOf('unsplit', '退出分栏');
        root.Vue.prototype.ncfAdminTabPinSplitLabel = textOf('pinSplit', '固定此分栏');
        root.Vue.prototype.ncfAdminTabUnpinSplitLabel = textOf('unpinSplit', '取消固定此分栏');
        root.Vue.prototype.ncfAdminTabSplitResizeLabel = textOf('splitResize', '拖动调整分栏宽度（左右方向键）');
        root.Vue.prototype.ncfAdminTabSplitLabel = textOf('split', '在左右分栏中打开');
        root.Vue.prototype.ncfAdminTabSplitFixLeftLabel = textOf('splitFixLeft', '固定左侧');
        root.Vue.prototype.ncfAdminTabSplitFixRightLabel = textOf('splitFixRight', '固定右侧');
        root.Vue.prototype.ncfAdminTabSplitUnpinLabel = textOf('splitUnpin', '取消固定分栏位置');
        root.Vue.prototype.ncfAdminTabSplitDissolveLabel = textOf('splitDissolve', '解散分栏');
        if (root.Vue.mixin) {
            root.Vue.mixin({
                mounted: function () {
                    if (this.$el && this.$el.id === 'app') {
                        bindTabScroller();
                    }
                }
            });
        }

        var embedded = root.document.body && root.document.body.classList.contains('ncf-admin-embedded');
        var params = new URLSearchParams(root.location.search || '');
        if (root.top !== root || embedded || params.get('embedded') === '1' || params.get('ncfShell') !== '1') {
            installPageBridge();
            console.debug('[NCF][AdminTabs] 当前文档不是标签外壳');
            return;
        }
        installShell(root.location.href);
    }

    var api = {
        MAX_ADMIN_TABS: MAX_ADMIN_TABS,
        MAX_PINNED_TABS: MAX_PINNED_TABS,
        STORAGE_KEY: STORAGE_KEY,
        parseAdminUrl: parseAdminUrl,
        createInitialState: createInitialState,
        openTab: openTab,
        activateTab: activateTab,
        splitTabs: splitTabs,
        toggleSplitPinned: toggleSplitPinned,
        setSplitRatio: setSplitRatio,
        isTabCrumbVisible: isTabCrumbVisible,
        exitSplit: exitSplit,
        reorderTab: reorderTab,
        closeTab: closeTab,
        closeOtherTabs: closeOtherTabs,
        toggleTabPinned: toggleTabPinned,
        toggleTabMaximized: toggleTabMaximized,
        applyMenuTitles: applyMenuTitles,
        updateTabPageTitle: updateTabPageTitle,
        returnToSource: returnToSource,
        accentColorFromUid: accentColorFromUid,
        moduleUidFromUrl: moduleUidFromUrl,
        tabScrollState: tabScrollState,
        shellPageHash: shellPageHash,
        shellAddress: shellAddress,
        pageUrlFromLocationHash: pageUrlFromLocationHash,
        rememberTabAddress: rememberTabAddress,
        notificationOptions: notificationOptions,
        createNotificationForwarder: createNotificationForwarder
    };

    root.NcfAdminTabs = api;
    if (typeof module !== 'undefined' && module.exports) {
        module.exports = api;
    }
    if (root.document && root.document.body) {
        install();
    } else if (root.document) {
        root.document.addEventListener('DOMContentLoaded', install);
    }
})(typeof window !== 'undefined' ? window : global);
