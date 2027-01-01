async (page) => {
  const siteRoot = 'http://localhost:5080';
  let menuRefreshCount = 0;

  await page.goto('about:blank');
  await page.setContent('<!doctype html><html><body class="ncf-admin-embedded"><div id="host"></div></body></html>');

  await page.evaluate(() => {
    window.__menuRefreshCount = 0;
    window.top = {
      ncfRefreshAdminMenu: () => {
        window.__menuRefreshCount += 1;
        return Promise.resolve();
      }
    };
  });

  await page.addScriptTag({ url: `${siteRoot}/js/Admin/global.js` });

  const hasShim = await page.evaluate(() => typeof window.ncfRefreshAdminMenu === 'function');
  if (!hasShim) {
    throw new Error('global.js did not expose ncfRefreshAdminMenu in embedded documents');
  }

  await page.evaluate(async () => {
    await window.ncfRefreshAdminMenu();
  });

  menuRefreshCount = await page.evaluate(() => window.__menuRefreshCount);
  if (menuRefreshCount !== 1) {
    throw new Error(`expected parent menu refresh to run once, got ${menuRefreshCount}`);
  }

  const startSource = await page.evaluate(async (url) => {
    const response = await fetch(url);
    return response.text();
  }, `${siteRoot}/js/Admin/Pages/XncfModule/Start.js`);

  if (!/Failed to refresh admin menu after state change/.test(startSource)) {
    throw new Error('Start.js is missing guarded menu refresh before reload');
  }
  if (!/window\.location\.reload\(\)/.test(startSource)) {
    throw new Error('Start.js no longer reloads the page after state changes');
  }

  return {
    ok: true,
    menuRefreshCount
  };
};