// Rollback rehearsal for ADR 0002 step 1: on one build, /daos with PER_VIEW_DATA off, on, then off again.
// Usage: PERF_PASSWORD=... node perf/scripts/rollback_rehearsal.mjs > perf/migration/step1-rollback-browser.md
import { createRequire } from 'node:module';
const require = createRequire('C:/Users/Salah Eddine/Desktop/sigao/SIGAO-3/package.json');
const { chromium } = require('@playwright/test');
const BASE = 'http://localhost:3000', API = 'http://localhost:5010/api';
const b = await chromium.launch();
const out = [];
for (const email of ['admin@onssa.gov.ma', 'perf.sm.0017@sigao.test']) {
  const tok = (await (await fetch(`${API}/auth/login`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ email, password: process.env.PERF_PASSWORD }) })).json()).token;
  const ctx = await b.newContext({ storageState: { cookies: [{ name: 'token', value: tok, domain: 'localhost', path: '/', expires: Math.floor(Date.now() / 1000) + 3600, httpOnly: false, secure: false, sameSite: 'Lax' }], origins: [{ origin: BASE, localStorage: [{ name: 'token', value: tok }, { name: 'auth-storage', value: JSON.stringify({ state: { token: tok }, version: 0 }) }] }] } });
  // The flag is read from sessionStorage at each load, so it can be flipped between reloads like a deploy-time switch
  await ctx.addInitScript(() => { const f = sessionStorage.getItem('flags'); if (f) window.__SIGAO_FLAGS__ = JSON.parse(f); });
  const page = await ctx.newPage();
  const setFlag = async (on) => {
    await page.goto(`${BASE}/favicon.ico`);
    await page.evaluate((v) => sessionStorage.setItem('flags', JSON.stringify({ PER_VIEW_DATA: v })), on);
  };
  const look = async (label) => {
    await page.goto(`${BASE}/daos`);
    await page.waitForSelector('table', { timeout: 60000 });
    await page.waitForTimeout(500);
    const info = await page.evaluate(() => {
      const text = document.body.innerText;
      const m = text.match(/Supervision des appels d.offres \((\d+)\)/);
      return { count: m ? m[1] : null, rows: document.querySelectorAll('table tbody tr').length, pager: /Page \d+ \/ \d+/.test(text) };
    });
    out.push(`| ${email} | ${label} | ${info.count} | ${info.rows} | ${info.pager ? 'yes' : 'no'} |`);
  };
  await setFlag(false); await look('1. flag off (before)');
  await setFlag(true); await look('2. flag on');
  await setFlag(false); await look('3. flag off again (rollback)');
  await ctx.close();
}
await b.close();
console.log(['# Step 1 rollback rehearsal (one build; flag switched per reload)\n', '| user | state | count in title | table rows rendered | pager |', '|---|---|---:|---:|---|', ...out].join('\n'));
