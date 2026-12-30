const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');

const admin = path.resolve(__dirname, '../../../Senparc.Areas.Admin');

test('Admin login keeps the original background layer visible above the page background', function () {
    const page = fs.readFileSync(
        path.join(admin, 'Areas/Admin/Pages/Login.cshtml'),
        'utf8');
    const loginCss = fs.readFileSync(
        path.join(admin, 'wwwroot/css/Admin/login/index.css'),
        'utf8');
    const themeCss = fs.readFileSync(
        path.join(admin, 'wwwroot/css/Admin/Shared/AdminTheme.css'),
        'utf8');

    assert.match(page, /<body class="ncf-admin-login">/);
    assert.match(loginCss, /body:before[\s\S]*background-image:\s*url\('\/images\/Admin\/base\/AdminLogin\/admin_login\.jpg'\)/);
    assert.match(loginCss, /body:before[\s\S]*z-index:\s*0/);
    assert.match(loginCss, /\.content[\s\S]*height:\s*100%[\s\S]*z-index:\s*1/);
    assert.match(loginCss, /\.login-container[\s\S]*height:\s*100%[\s\S]*min-height:\s*100vh/);
    assert.match(themeCss, /body\.ncf-admin-login #app,\s*body\.ncf-admin-login \.content[\s\S]*background:\s*transparent !important/);
});
