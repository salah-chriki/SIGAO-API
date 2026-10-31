// Rollback rehearsal for ADR 0002 step 2: Admin hard-loads /dashboard with PER_VIEW_DATA off, on, then off again,
// on one build. Records whether the full project list was requested and the actions the pending-actions widget lists.
// Usage: PERF_PASSWORD=... node perf/scripts/rollback_rehearsal_step2.mjs > perf/migration/step2-rollback-browser.md
import { createRequire } from 'node:module';
const require = createRequire('C:/Users/Salah Eddine/Desktop/sigao/SIGAO-3/package.json');
const { chromium } = require('@playwright/test');
const BASE = 'http://localhost:3000', API = 'http://localhost:5010/api';
const b = await chromium.launch();
const out = [];
const tok = (await (await fetch(`${API}/auth/login`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ email: 'admin@onssa.gov.ma', password: process.env.PERF_PASSWORD }) })).json()).token;
const ctx = await b.newContext({ storageState: { cookies: [{ name: 'token', value: tok, domain: 'localhost', path: '/', expires: Math.floor(Date.now() / 1000) + 3600, httpOnly: false, secure: false, sameSite: 'Lax' }], origins: [{ origin: BASE, localStorage: [{ name: 'token', value: tok }, { name: 'auth-storage', value: JSON.stringify({ state: { token: tok }, version: 0 }) }] }] } });
await ctx.addInitScript(() => { const f = sessionStorage.getItem('flags'); if (f) window.__SIGAO_FLAGS__ = JSON.parse(f); });
const page = await ctx.newPage();
let requested = [];
page.on('request', r => {
  if (r.method() === 'POST' && 'next-action' in r.headers()) {
    const m = (r.postData() ?? '').match(/"([a-z][\w\-/]*)"/i);
    if (m) requested.push(m[1]);
  }
});
const setFlag = async (on) => {
  await page.goto(`${BASE}/favicon.ico`);
  await page.evaluate((v) => sessionStorage.setItem('flags', JSON.stringify({ PER_VIEW_DATA: v })), on);
};
const look = async (label) => {
  requested = [];
  await page.goto(`${BASE}/dashboard`);
  await page.getByText("File d'Actions en Attente").waitFor({ timeout: 120000 });
  await page.waitForFunction(() => {
    const card = [...document.querySelectorAll('div')].find(d => d.textContent?.startsWith("File d'Actions en Attente"));
    return card && card.closest('.h-full')?.querySelectorAll('a').length > 0;
  }, null, { timeout: 120000 });
  const actions = await page.evaluate(() => {
    const card = [...document.querySelectorAll('div.h-full')].find(d => d.textContent?.includes("File d'Actions en Attente"));
    return [...card.querySelectorAll('a')].map(a => a.getAttribute('href') + '|' + a.closest('div.flex.items-start')?.querySelector('p')?.textContent);
  });
  out.push({ label, fullList: requested.includes('projects'), actions });
};
await setFlag(false); await look('1. flag off (before)');
await setFlag(true); await look('2. flag on');
await setFlag(false); await look('3. flag off again (rollback)');
await ctx.close();
await b.close();
const same = JSON.stringify(out[0].actions) === JSON.stringify(out[1].actions) && JSON.stringify(out[0].actions) === JSON.stringify(out[2].actions);
console.log(['# Step 2 rollback rehearsal (Admin, hard load of /dashboard; one build, flag switched per reload)\n',
  '| state | full project list requested | pending actions listed |', '|---|---|---:|',
  ...out.map(o => `| ${o.label} | ${o.fullList ? 'yes' : 'no'} | ${o.actions.length} |`), '',
  `Same actions, in the same order, in all three states: **${same ? 'yes' : 'NO'}**`].join('\n'));
