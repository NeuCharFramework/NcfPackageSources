const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const pagesRoot = path.resolve(
    __dirname,
    '../../../../../src/Extensions/Senparc.Xncf.WeixinManager/Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager');

test('Weixin Vue bindings do not treat server-rendered localized text as JavaScript identifiers', function () {
    const files = [
        path.join(pagesRoot, 'OpenPlatform/Authorization.cshtml'),
        path.join(pagesRoot, 'CustomerService/Index.cshtml')
    ];

    for (const file of files) {
        const source = fs.readFileSync(file, 'utf8');
        assert.doesNotMatch(source, /:[\w-]+="@XR\[/, file);
    }

    const authorization = fs.readFileSync(files[0], 'utf8');
    assert.match(authorization, /:title="ncfST\('OpenPlatform\.AuthorizerInfo'\)"/);
});
