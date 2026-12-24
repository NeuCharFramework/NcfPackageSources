(function (root, factory) {
    if (typeof module === 'object' && module.exports) {
        module.exports = factory();
    } else {
        root.NcfAdminNavMenu = factory();
    }
})(typeof window !== 'undefined' ? window : this, function () {
    'use strict';

    function nodeId(node) {
        if (!node) {
            return '';
        }
        var value = node.id !== undefined && node.id !== null ? node.id : node.index;
        return value === undefined || value === null ? '' : String(value);
    }

    function nodeIndex(node) {
        if (!node) {
            return '';
        }
        var value = node.index !== undefined && node.index !== null ? node.index : node.id;
        return value === undefined || value === null ? '' : String(value);
    }

    function normalizeUrl(url) {
        var raw = String(url || '').trim();
        if (!raw) {
            return '';
        }
        try {
            var parsed = new URL(raw, 'http://localhost');
            ['embedded', 'ncfTab', 'ncfShell', 'ncfOpen'].forEach(function (name) {
                parsed.searchParams.delete(name);
            });
            if (typeof parsed.searchParams.sort === 'function') {
                parsed.searchParams.sort();
            }
            var pathname = parsed.pathname.replace(/\/+$/, '') || '/';
            return pathname.toLowerCase()
                + (parsed.search ? parsed.search.toLowerCase() : '');
        } catch (error) {
            return raw
                .replace(/^https?:\/\/[^/]+/i, '')
                .replace(/[?&](embedded|ncfTab|ncfShell|ncfOpen)=[^&]*/gi, '')
                .replace(/[?&]$/, '')
                .toLowerCase();
        }
    }

    function findMenuPathByValue(menuList, matcher) {
        function visit(list, ancestors) {
            for (var i = 0; i < (list || []).length; i += 1) {
                var item = list[i];
                var path = (ancestors || []).concat([item]);
                if (matcher(item)) {
                    return path;
                }
                var nested = visit(item && item.children, path);
                if (nested) {
                    return nested;
                }
            }
            return null;
        }

        return visit(menuList, []);
    }

    function findMenuPath(menuList, targetIndex, targetUrl) {
        var wantedIndex = targetIndex === undefined || targetIndex === null || targetIndex === ''
            ? ''
            : String(targetIndex);
        var wantedUrl = normalizeUrl(targetUrl);
        var path = wantedIndex
            ? findMenuPathByValue(menuList, function (item) {
                return nodeIndex(item) === wantedIndex;
            })
            : null;

        // Generated menu IDs can change when a module is published, hidden, or
        // unavailable. Fall back to the stable URL so an existing tab still
        // resolves to the correct level.
        if (!path && wantedUrl) {
            path = findMenuPathByValue(menuList, function (item) {
                return normalizeUrl(item.url) === wantedUrl;
            });
        }

        return path || [];
    }

    function navigationPathForMenuPath(menuPath) {
        if (!menuPath || !menuPath.length) {
            return [];
        }
        var target = menuPath[menuPath.length - 1];
        var targetHasChildren = target && target.children && target.children.length;
        var visiblePath = targetHasChildren
            ? menuPath
            : menuPath.slice(0, -1);
        return visiblePath.map(nodeId);
    }

    function openedPath(menuPath) {
        var result = [];
        var focused = false;
        (menuPath || []).forEach(function (item) {
            var children = item && item.children || [];
            if (item && item.isXncfModule) {
                focused = true;
            }
            if (!focused && children.length) {
                result.push(nodeIndex(item));
            }
        });
        return result;
    }

    function navigationForTarget(menuList, targetIndex, targetUrl) {
        var path = findMenuPath(menuList, targetIndex, targetUrl);
        return {
            menuPath: path,
            navigationPath: navigationPathForMenuPath(path),
            openedMenus: openedPath(path),
            targetId: path.length ? nodeIndex(path[path.length - 1]) : ''
        };
    }

    function findNodeById(list, id) {
        var wanted = String(id === undefined || id === null ? '' : id);
        for (var i = 0; i < (list || []).length; i += 1) {
            if (nodeId(list[i]) === wanted) {
                return list[i];
            }
        }
        return null;
    }

    function childrenAtPath(menuList, path) {
        var items = menuList || [];
        var nodes = [];
        (path || []).forEach(function (id) {
            var node = findNodeById(items, id);
            if (!node) {
                items = [];
                return;
            }
            nodes.push(node);
            items = node.children || [];
        });
        return {
            items: items,
            nodes: nodes,
            valid: nodes.length === (path || []).length
        };
    }

    return {
        childrenAtPath: childrenAtPath,
        findMenuPath: findMenuPath,
        navigationPathForMenuPath: navigationPathForMenuPath,
        navigationForTarget: navigationForTarget,
        nodeId: nodeId,
        nodeIndex: nodeIndex
    };
});
