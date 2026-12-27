'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { test } = require('node:test');

const pageRoot = path.resolve(__dirname,
    '../../Senparc.Xncf.WeixinManager/Areas/Admin/Pages/WeixinManager/MiniProgram');
const page = fs.readFileSync(path.join(pageRoot, 'Analytics.cshtml'), 'utf8');
const pageModel = fs.readFileSync(path.join(pageRoot, 'Analytics.cshtml.cs'), 'utf8');
const service = fs.readFileSync(
    path.join(pageRoot, '../../../../../Domain/Services/WeixinMiniProgramAnalyticsService.cs'),
    'utf8');

test('Mini Program analytics page exposes the DataCube workflow', () => {
    assert.match(page, /handler=AnalyticsAjax/);
    assert.match(page, /beginDate/);
    assert.match(page, /endDate/);
    assert.match(pageModel, /WeixinMiniProgramAnalyticsService/);
    assert.match(pageModel, /GetAsync/);
    assert.match(service, /DataCubeApi\.GetWeAnalysisAppidDailySummaryTrendAsync/);
    assert.match(service, /DataCubeApi\.GetWeAnalysisAppidDailyVisitTrendAsync/);
    assert.match(service, /DataCubeApi\.GetWeAnalysisAppidVisitPageAsync/);
    assert.match(service, /mini-program\.datacube\.analytics/);
});
