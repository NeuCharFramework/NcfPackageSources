(function (root, factory) {
    if (typeof module === 'object' && module.exports) {
        module.exports = factory();
    } else {
        root.NcfAdminModuleColor = factory();
    }
})(typeof window !== 'undefined' ? window : this, function () {
    'use strict';

    var colors = ['#60a5fa', '#a78bfa', '#34d399', '#fbbf24', '#fb7185', '#22d3ee', '#fb923c', '#4ade80'];

    function fromUid(uid) {
        var key = String(uid || '').trim().toLowerCase();
        if (!key) {
            return '';
        }

        var hash = 0;
        for (var index = 0; index < key.length; index += 1) {
            hash = ((hash << 5) - hash + key.charCodeAt(index)) | 0;
        }
        return colors[(hash >>> 0) % colors.length];
    }

    return { fromUid: fromUid };
});
