// Renders the brand assets from their vector sources. Usage: node Tools/Branding/render.cjs
// Requires Playwright with Chromium (npm i -g playwright && npx playwright install chromium).
const { chromium } = require('playwright');
const path = require('path');
(async () => {
  const out = path.join(__dirname, '../../Assets/PlanetResort/Branding');
  const browser = await chromium.launch();
  const page = await browser.newPage({ viewport: { width: 1024, height: 1024 }, deviceScaleFactor: 1 });
  await page.goto('file://' + path.join(__dirname, 'icon.svg'));
  await page.screenshot({ path: path.join(out, 'AppIcon.png') });
  await page.setViewportSize({ width: 1024, height: 512 });
  await page.goto('file://' + path.join(__dirname, 'logo.html'));
  await page.waitForTimeout(400);
  await page.screenshot({ path: path.join(out, 'SplashLogo.png'), omitBackground: true });
  await browser.close();
  console.log('rendered to', out);
})();
