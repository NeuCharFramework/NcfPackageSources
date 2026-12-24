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
        return String(url || '')
            .replace(/^https?:\/\/[^/]+/i, '')
            .replace(/[?&](embedded|ncfTab)=1(?=&|$)/gi, '')
            .replace(/[?&]$/, '')
            .toLowerCase();
    }

    function findMenuPath(menuList, targetIndex, targetUrl) {
        var wantedIndex = targetIndex === undefined || targetIndex === null || targetIndex === ''
            ? ''
            : String(targetIndex);
        var wantedUrl = normalizeUrl(targetUrl);

        function visit(list, ancestors) {
            for (var i = 0; i < (list || []).length; i += 1) {
                var item = list[i];
                var path = (ancestors || []).concat([item]);
                var indexMatches = wantedIndex && nodeIndex(item) === wantedIndex;
                var urlMatches = wantedUrl && normalizeUrl(item.url) === wantedUrl;
                if (indexMatches || (!wantedIndex && urlMatches)) {
                    return path;
                }
                var nested = visit(item && item.children, path);
                if (nested) {
                    return nested;
                }
            }
            return null;
        }

        return visit(menuList, []) || [];
    }

    function drilldownPath(menuPath) {
        var result = [];
        var focused = false;
        (menuPath || []).forEach(function (item) {
            var children = item && item.children || [];
            if (item && item.isXncfModule) {
                focused = true;
            }
            if (focused && children.length) {
                result.push(nodeId(item));
            }
        });
        return result;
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
            navigationPath: drilldownPath(path),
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
                return;
            }
            nodes.push(node);
            items = node.children || [];
        });
        return {
            items: items,
            nodes: nodes
        };
    }

    return {
        childrenAtPath: childrenAtPath,
        findMenuPath: findMenuPath,
        navigationForTarget: navigationForTarget,
        nodeId: nodeId,
        nodeIndex: nodeIndex
    };
});
