async page => {
  const admin = 'tools/NcfWebAdminBaseline/Senparc.Areas.Admin';
  const siteRoot = 'http://ncf-xncf-state.test';
  let menuRefreshCount = 0;

  await page.route(siteRoot + '/**', async route => {
    const pathname = route.request().url().slice(siteRoot.length).split('?')[0];
    if (pathname === '/js/Admin/global.js') {
      await route.fulfill({ path: admin + '/wwwroot/js/Admin/global.js' });
      return;
    }
    if (pathname === '/js/Admin/Pages/XncfModule/Start.js') {
      await route.fulfill({ path: admin + '/wwwroot/js/Admin/Pages/XncfModule/start.js' });
      return;
    }
    await route.fulfill({ status: 404, body: 'missing ' + pathname });
  });

  await page.goto(siteRoot + '/embedded-check');
  await page.evaluate(() => {
    document.body.classList.add('ncf-admin-embedded');
  });

  await page.addScriptTag({ content: 'var Vue = { prototype: {} };' });
  await page.addScriptTag({ url: `${siteRoot}/js/Admin/global.js` });

  const shimState = await page.evaluate(async () => {
    if (typeof window.ncfRefreshAdminMenu !== 'function') {
      return { hasShim: false };
    }
    await window.ncfRefreshAdminMenu();
    return {
      hasShim: true,
      delegatesToParent: window.top !== window
    };
  });

  if (!shimState.hasShim) {
    throw new Error('global.js did not expose ncfRefreshAdminMenu in embedded documents');
  }

  const startSource = await page.evaluate(async (url) => {
    const response = await fetch(url);
    return response.text();
  }, siteRoot + '/js/Admin/Pages/XncfModule/Start.js');

  if (!/Failed to refresh admin menu after state change/.test(startSource)) {
    throw new Error('Start.js is missing guarded menu refresh before reload');
  }
  if (!/window\.location\.reload\(\)/.test(startSource)) {
    throw new Error('Start.js no longer reloads the page after state changes');
  }

  return {
    ok: true,
    shimState
  };
}