(function (root) {
    'use strict';

    var STORAGE_KEY = 'ncf.admin.theme';
    var MESSAGE_TYPE = 'ncf-admin-theme';
    var READY_MESSAGE_TYPE = 'ncf-admin-theme-ready';
    var PREFERENCES = {
        system: true,
        light: true,
        dark: true
    };

    function normalizePreference(value) {
        var normalized = String(value || '').toLowerCase();
        return PREFERENCES[normalized] ? normalized : 'system';
    }

    function resolveTheme(preference, systemPrefersDark) {
        var normalized = normalizePreference(preference);
        return normalized === 'dark' || (normalized === 'system' && systemPrefersDark)
            ? 'dark'
            : 'light';
    }

    function getOrigin() {
        return root.location && root.location.origin
            ? root.location.origin
            : '*';
    }

    function createController() {
        var preference = 'system';
        var theme = 'light';
        var listeners = [];
        var mediaQuery = null;
        var initialized = false;

        function systemPrefersDark() {
            return !!(root.matchMedia
                && root.matchMedia('(prefers-color-scheme: dark)').matches);
        }

        function readPreference() {
            try {
                return normalizePreference(root.localStorage.getItem(STORAGE_KEY));
            } catch (error) {
                return 'system';
            }
        }

        function writePreference(value) {
            try {
                root.localStorage.setItem(STORAGE_KEY, value);
            } catch (error) {
                console.debug('[NCF][AdminTheme] 主题偏好无法持久化', error && error.message);
            }
        }

        function updateSelectors() {
            if (!root.document) {
                return;
            }
            root.document.querySelectorAll('[data-admin-theme-select]').forEach(function (select) {
                select.value = preference;
            });
        }

        function notify() {
            var detail = {
                preference: preference,
                theme: theme
            };
            listeners.slice().forEach(function (listener) {
                listener(detail);
            });
            if (root.dispatchEvent && typeof root.CustomEvent === 'function') {
                root.dispatchEvent(new root.CustomEvent('ncf-admin-theme-change', { detail: detail }));
            }
        }

        function apply(nextPreference, shouldNotify) {
            preference = normalizePreference(nextPreference);
            theme = resolveTheme(preference, systemPrefersDark());
            if (root.document && root.document.documentElement) {
                root.document.documentElement.setAttribute('data-admin-theme', theme);
                root.document.documentElement.setAttribute('data-admin-theme-preference', preference);
            }
            updateSelectors();
            if (shouldNotify) {
                notify();
            }
        }

        function sendToWindow(targetWindow) {
            if (!targetWindow || typeof targetWindow.postMessage !== 'function') {
                return;
            }
            targetWindow.postMessage({
                type: MESSAGE_TYPE,
                preference: preference,
                theme: theme
            }, getOrigin());
        }

        function syncFrames() {
            if (!root.document || root.top !== root) {
                return;
            }
            root.document.querySelectorAll('iframe').forEach(function (frame) {
                sendToWindow(frame.contentWindow);
                if (frame.getAttribute('data-ncf-theme-bound') === '1') {
                    return;
                }
                frame.setAttribute('data-ncf-theme-bound', '1');
                frame.addEventListener('load', function () {
                    sendToWindow(frame.contentWindow);
                });
            });
        }

        function observeFrames() {
            if (root.top !== root || !root.MutationObserver || !root.document || !root.document.body) {
                return;
            }
            new root.MutationObserver(function (records) {
                var hasNewFrame = records.some(function (record) {
                    return Array.prototype.some.call(record.addedNodes || [], function (node) {
                        return node.nodeType === 1
                            && (node.tagName === 'IFRAME' || node.querySelector('iframe'));
                    });
                });
                if (hasNewFrame) {
                    syncFrames();
                }
            }).observe(root.document.body, { childList: true, subtree: true });
        }

        function handleMessage(event) {
            if (!event || event.origin !== getOrigin() || !event.data) {
                return;
            }
            if (event.data.type === READY_MESSAGE_TYPE && root.top === root) {
                sendToWindow(event.source);
                return;
            }
            if (event.data.type === MESSAGE_TYPE) {
                apply(event.data.preference, true);
                syncFrames();
            }
        }

        function handleSystemThemeChange() {
            if (preference === 'system') {
                apply(preference, true);
                syncFrames();
            }
        }

        function initialize() {
            if (initialized) {
                return;
            }
            initialized = true;
            apply(readPreference(), false);
            if (root.matchMedia) {
                mediaQuery = root.matchMedia('(prefers-color-scheme: dark)');
                if (typeof mediaQuery.addEventListener === 'function') {
                    mediaQuery.addEventListener('change', handleSystemThemeChange);
                } else if (typeof mediaQuery.addListener === 'function') {
                    mediaQuery.addListener(handleSystemThemeChange);
                }
            }
            if (root.addEventListener) {
                root.addEventListener('storage', function (event) {
                    if (event.key === STORAGE_KEY) {
                        apply(event.newValue, true);
                        syncFrames();
                    }
                });
                root.addEventListener('message', handleMessage);
            }
            if (root.document && root.document.readyState === 'loading') {
                root.document.addEventListener('DOMContentLoaded', function () {
                    updateSelectors();
                    syncFrames();
                    observeFrames();
                    if (root.top !== root) {
                        root.parent.postMessage({ type: READY_MESSAGE_TYPE }, getOrigin());
                    }
                });
            } else {
                updateSelectors();
                syncFrames();
                observeFrames();
            }
            if (root.top !== root && root.parent && root.parent !== root) {
                root.parent.postMessage({ type: READY_MESSAGE_TYPE }, getOrigin());
            }
        }

        return {
            getPreference: function () {
                return preference;
            },
            getTheme: function () {
                return theme;
            },
            setPreference: function (value) {
                var nextPreference = normalizePreference(value);
                writePreference(nextPreference);
                apply(nextPreference, true);
                syncFrames();
            },
            subscribe: function (listener) {
                if (typeof listener !== 'function') {
                    return function () { };
                }
                listeners.push(listener);
                listener({ preference: preference, theme: theme });
                return function () {
                    listeners = listeners.filter(function (item) {
                        return item !== listener;
                    });
                };
            },
            initialize: initialize
        };
    }

    var controller = root.NcfAdminTheme || createController();
    root.NcfAdminTheme = controller;
    controller.initialize();

    if (typeof module !== 'undefined' && module.exports) {
        module.exports = {
            normalizePreference: normalizePreference,
            resolveTheme: resolveTheme
        };
    }
})(typeof window !== 'undefined' ? window : globalThis);
