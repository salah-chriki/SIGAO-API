// Round 4 browser measurements on a production build (next start), cold context per run:
//  - /alertes as Admin (5,188 alerts on the perf DB): time from navigation to the list painted, long-task total,
//    DOM size, and the slowest interaction while typing a search (Event Timing, as INP);
//  - /dashboard as the busiest SM: bytes of every server-action / API response (the bell's share).
// Usage: PERF_PASSWORD=... node web-measure.mjs <label> [reps=3]   env: BASE_URL (3100), API_URL (5013)
import { createRequire } from 'node:module';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const here = path.dirname(fileURLToPath(import.meta.url));
const require = createRequire(path.resolve(here, '../../../../SIGAO-3/package.json'));
const { chromium } = require('@playwright/test');
const BASE = process.env.BASE_URL ?? 'http://localhost:3100';
const API = process.env.API_URL ?? 'http://localhost:5013/api';
const label = process.argv[2] ?? 'run'; const reps = Number(process.argv[3] ?? 3);

async function token(email) {
  const r = await fetch(`${API}/auth/login`, { method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, password: process.env.PERF_PASSWORD }) });
  return (await r.json()).token;
}
async function context(browser, email) {
  const t = await token(email); const u = new URL(BASE);
  const ctx = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  await ctx.addCookies([{ name: 'token', value: t, domain: u.hostname, path: '/', httpOnly: false, secure: false, sameSite: 'Lax' }]);
  await ctx.addInitScript(([tok]) => {
    localStorage.setItem('token', tok);
    localStorage.setItem('auth-storage', JSON.stringify({ state: { token: tok }, version: 0 }));
    window.__lt = 0; window.__ev = [];
    new PerformanceObserver(l => l.getEntries().forEach(e => (window.__lt += e.duration))).observe({ type: 'longtask', buffered: true });
    new PerformanceObserver(l => l.getEntries().forEach(e => e.interactionId && window.__ev.push(e.duration)))
      .observe({ type: 'event', buffered: true, durationThreshold: 16 });
  }, [t]);
  return ctx;
}
const median = a => [...a].sort((x, y) => x - y)[Math.floor(a.length / 2)];

const browser = await chromium.launch();
const out = { label, alertes: [], dashboardSM: [] };
for (let i = 0; i < reps; i++) {
  // /alertes, Admin
  {
    const ctx = await context(browser, 'admin@onssa.gov.ma'); const page = await ctx.newPage();
    const t0 = Date.now();
    await page.goto(`${BASE}/alertes`);
    await page.locator('section[aria-labelledby^="alertes-"] li').first().waitFor({ timeout: 120000 });
    await page.evaluate(() => new Promise(r => requestAnimationFrame(() => setTimeout(r, 0))));
    const listMs = Date.now() - t0;
    const shown = await page.locator('section[aria-labelledby^="alertes-"] li').count();
    const dom = await page.evaluate(() => document.getElementsByTagName('*').length);
    const ltLoad = await page.evaluate(() => window.__lt);
    await page.evaluate(() => (window.__ev = []));
    const search = page.locator('#alert-search');
    await search.click();
    await search.pressSequentially('march', { delay: 120 });
    await page.waitForTimeout(1500);
    await search.fill('');
    await page.waitForTimeout(1500);
    const ev = await page.evaluate(() => window.__ev);
    out.alertes.push({ listMs, shown, dom, longTasksLoadMs: Math.round(ltLoad), worstInteractionMs: Math.max(0, ...ev), interactions: ev.length });
    await ctx.close();
  }
  // /dashboard, busiest SM: bytes moved
  {
    const ctx = await context(browser, 'perf.sm.0017@sigao.test'); const page = await ctx.newPage();
    const responses = [];
    page.on('response', async r => {
      const req = r.request();
      if (req.method() === 'POST' || r.url().includes('/api/')) {
        try { const b = await r.body(); responses.push({ url: r.url().replace(BASE, ''), action: req.headers()['next-action'] ? 'server action' : '', bytes: b.length }); } catch {}
      }
    });
    const t0 = Date.now();
    await page.goto(`${BASE}/dashboard`);
    await page.waitForLoadState('networkidle', { timeout: 120000 });
    const settledMs = Date.now() - t0;
    const bell = await page.locator('header button[aria-label^="Notifications"]').getAttribute('aria-label').catch(() => null);
    out.dashboardSM.push({ settledMs, totalBytes: responses.reduce((s, r) => s + r.bytes, 0), largest: responses.sort((a, b) => b.bytes - a.bytes).slice(0, 4), bell });
    await ctx.close();
  }
}
await browser.close();
out.summary = {
  alertesListMs: median(out.alertes.map(r => r.listMs)), alertesWorstInteractionMs: median(out.alertes.map(r => r.worstInteractionMs)),
  alertesLongTasksMs: median(out.alertes.map(r => r.longTasksLoadMs)), alertesDom: median(out.alertes.map(r => r.dom)),
  smDashboardSettledMs: median(out.dashboardSM.map(r => r.settledMs)), smDashboardBytes: median(out.dashboardSM.map(r => r.totalBytes)),
};
fs.mkdirSync(path.join(here, '../raw'), { recursive: true });
fs.writeFileSync(path.join(here, `../raw/web-${label}.json`), JSON.stringify(out, null, 2));
console.log(JSON.stringify(out.summary, null, 1)); console.log(JSON.stringify(out.dashboardSM[0], null, 1));
