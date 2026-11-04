// Scripted browser journeys (Phase 0 J1–J4) with per-run metrics.
//
// For each journey × role × repetition, in a fresh browser context (cold browser cache, warm server):
//   - every /api request: start/end relative to the step start, status, response body bytes
//   - LCP (hard navigations only), INP-style max interaction latency (Event Timing), long-task time, JS heap
//   - step durations: action → "settled" (no /api request in flight for QUIET_MS and no skeleton visible)
// Run 1 of each journey also records a Chrome performance trace.
//
// Usage (from anywhere; Playwright is loaded from SIGAO-3/node_modules):
//   PERF_PASSWORD=... node perf/scripts/journeys.mjs <label> [reps=5] [journeys=J1,J2,J3,J4]
// Output: perf/raw/journeys/<label>/*.json (+ *.trace.json.gz)
// Mutating steps (J3 transmit to CE, J4 upload) consume one DAO per run: rebuild the DB (datagen/run.sh) between labels.
import { createRequire } from 'node:module';
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const perfDir = path.resolve(here, '..');
const webDir = path.resolve(perfDir, '../../SIGAO-3');
const require = createRequire(path.join(webDir, 'package.json'));
const { chromium } = require('@playwright/test');

const BASE = process.env.BASE_URL ?? 'http://localhost:3000';
const API = process.env.API_URL ?? 'http://localhost:5010/api';
const PASSWORD = process.env.PERF_PASSWORD;
const SQL_SERVER = process.env.SQL_SERVER ?? '.\\SQLEXPRESS01';
const DB = process.env.PERF_DB ?? 'SIGAO_DB_PERF';
const QUIET_MS = 750;
const STEP_TIMEOUT_MS = 180_000;
const PDF = path.join(webDir, 'e2e/fixtures/files/sample.pdf');

const USERS = {
  ADMIN: 'admin@onssa.gov.ma',
  SM: 'perf.sm.0017@sigao.test', // busiest SM: 689 projects in scope, ~2.3k notifications
  ST: 'perf.st.0064@sigao.test', // ST with the most own projects
};

const [label, repsArg, journeysArg] = process.argv.slice(2);
if (!label || !PASSWORD) {
  console.error('usage: PERF_PASSWORD=... node journeys.mjs <label> [reps] [J1,J2,J3,J4]');
  process.exit(2);
}
const REPS = Number(repsArg ?? 5);
const JOURNEYS = (journeysArg ?? 'J1,J2,J3,J4').split(',');
const ROLES = process.env.ROLES ? process.env.ROLES.split(',') : null;  // e.g. ROLES=ADMIN to measure one role
// e.g. FLAGS='{"SESSION_BOOTSTRAP":true}': feature flags for this browser (window.__SIGAO_FLAGS__), so one build serves both paths
const FLAGS = process.env.FLAGS ? JSON.parse(process.env.FLAGS) : null;
const outDir = path.join(perfDir, 'raw/journeys', label);
fs.mkdirSync(outDir, { recursive: true });

function sql(query) {
  const out = execFileSync('sqlcmd', ['-S', SQL_SERVER, '-E', '-C', '-d', DB, '-h', '-1', '-W', '-Q', `SET NOCOUNT ON; ${query}`], { encoding: 'utf8' });
  return out.split(/\r?\n/).map(s => s.trim()).filter(Boolean);
}

async function apiLogin(email) {
  const res = await fetch(`${API}/auth/login`, {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, password: PASSWORD }),
  });
  if (!res.ok) throw new Error(`login ${email}: ${res.status}`);
  return (await res.json()).token;
}

// Same storage shape the e2e helpers use (e2e/helpers/auth.ts buildStorageState).
function storageState(token) {
  const url = new URL(BASE);
  return {
    cookies: [{ name: 'token', value: token, domain: url.hostname, path: '/', expires: Math.floor(Date.now() / 1000) + 86400, httpOnly: false, secure: false, sameSite: 'Lax' }],
    origins: [{ origin: BASE, localStorage: [{ name: 'token', value: token }, { name: 'auth-storage', value: JSON.stringify({ state: { token }, version: 0 }) }] }],
  };
}

const OBSERVERS = () => {
  window.__perf = { lcp: null, interactions: {}, longTaskMs: 0 };
  new PerformanceObserver(l => { for (const e of l.getEntries()) window.__perf.lcp = Math.round(e.startTime); })
    .observe({ type: 'largest-contentful-paint', buffered: true });
  new PerformanceObserver(l => {
    for (const e of l.getEntries()) {
      if (!e.interactionId) continue;
      const cur = window.__perf.interactions[e.interactionId];
      if (!cur || e.duration > cur.duration) window.__perf.interactions[e.interactionId] = { name: e.name, duration: Math.round(e.duration) };
    }
  }).observe({ type: 'event', buffered: true, durationThreshold: 16 });
  new PerformanceObserver(l => { for (const e of l.getEntries()) window.__perf.longTaskMs += e.duration; })
    .observe({ type: 'longtask', buffered: true });
};

// Data traffic is either a REST call through the /api rewrite or a Next.js Server Action
// (POST to the page URL with a `next-action` header; lib/api.ts fetchFromApi proxies to the .NET API).
function isDataRequest(r) {
  return r.url().includes('/api/') || (r.method() === 'POST' && 'next-action' in r.headers());
}

function describe(r) {
  const u = new URL(r.url());
  if (u.pathname.includes('/api/')) return u.pathname + u.search;
  // Server Action args are JSON-encoded in the body; the first string arg is the API path for fetchFromApi
  // JWTs (the SESSION_BOOTSTRAP action takes the token as an argument) must never land in /perf output
  const body = (r.postData() ?? '').replace(/eyJ[\w-]+\.[\w-]+\.[\w-]+/g, '<jwt>');
  const m = body.match(/"([a-z][\w\-/{}?=&.]*)"/i);
  return `action:${m ? m[1] : body.slice(0, 60)} @${u.pathname}`;
}

class Run {
  constructor(page, name) {
    this.page = page; this.name = name; this.steps = []; this.inflight = new Set();
    this.requests = []; this.stepStart = performance.now(); this.lastActivity = performance.now();
    page.on('request', r => {
      if (!isDataRequest(r)) return;
      this.inflight.add(r); r.__t0 = performance.now(); this.lastActivity = r.__t0;
    });
    const done = async (r, failed) => {
      if (!this.inflight.has(r)) return;
      const t1 = performance.now();
      let bytes = null, status = null;
      try { bytes = (await r.sizes()).responseBodySize; } catch { /* aborted */ }
      try { status = (await r.response())?.status() ?? null; } catch { /* aborted */ }
      this.requests.push({ step: this.current, method: r.method(), path: describe(r), status, failed,
        bytes, start: Math.round(r.__t0 - this.stepStart), end: Math.round(t1 - this.stepStart) });
      this.lastActivity = performance.now();
      this.inflight.delete(r);
    };
    page.on('requestfinished', r => done(r, false));
    page.on('requestfailed', r => done(r, true));
  }

  // Settled = nothing in flight and no skeleton visible for QUIET_MS. Returns the time of the last activity.
  async settled() {
    const deadline = performance.now() + STEP_TIMEOUT_MS;
    while (performance.now() < deadline) {
      const skeleton = await this.page.locator('.animate-pulse:visible').count().catch(() => 0);
      if (skeleton > 0 || this.inflight.size > 0) this.lastActivity = performance.now();
      else if (performance.now() - this.lastActivity >= QUIET_MS) return this.lastActivity;
      await new Promise(r => setTimeout(r, 50));
    }
    throw new Error(`${this.name}/${this.current}: not settled after ${STEP_TIMEOUT_MS} ms`);
  }

  // Step time = action start → max(action resolved, last request finished / skeleton seen).
  async step(name, action) {
    this.current = name;
    const t0 = this.stepStart = this.lastActivity = performance.now();
    await action();
    const actionDone = performance.now();
    const lastActivity = await this.settled();
    this.steps.push({ name, ms: Math.round(Math.max(actionDone, lastActivity) - t0) });
  }

  async vitals() {
    return this.page.evaluate(() => ({
      lcp: window.__perf?.lcp ?? null,
      inp: Math.max(0, ...Object.values(window.__perf?.interactions ?? {}).map(i => i.duration)),
      interactions: Object.values(window.__perf?.interactions ?? {}),
      longTaskMs: Math.round(window.__perf?.longTaskMs ?? 0),
      heapMB: performance.memory ? Math.round(performance.memory.usedJSHeapSize / 1048576) : null,
    }));
  }
}

async function typeSlowly(page, locator, text) {
  await locator.click();
  for (const ch of text) { await page.keyboard.type(ch); await page.waitForTimeout(120); }
}

const journeys = {
  // J1: login form → role dashboard settled. Soft navigation after submit, so LCP is the /login page's.
  async J1({ page, run, email }) {
    await run.step('load-login', () => page.goto(`${BASE}/login`));
    await run.step('submit-to-dashboard', async () => {
      await page.locator('input[type="email"]').fill(email);
      await page.locator('input[type="password"]').fill(PASSWORD);
      await page.getByRole('button', { name: /Se connecter/i }).click();
      await page.waitForURL(/\/(dashboard|daos|overview)/, { timeout: STEP_TIMEOUT_MS });
    });
  },
  // J2: hard load of /daos, then search typing (INP) and a stage filter change.
  async J2({ page, run }) {
    await run.step('load-daos', () => page.goto(`${BASE}/daos`));
    run.vitalsAfterLoad = await run.vitals();
    await run.step('type-search', () => typeSlowly(page, page.getByPlaceholder(/Titre, référence/i), 'lab'));
    await run.step('filter-stage', async () => {
      await page.getByRole('combobox').nth(1).click();
      await page.getByRole('option').nth(2).click();
    });
  },
  // J3: hard load of a DAO detail as SM, consult the 3 required documents, transmit to CE. As Admin (added for
  // perf/adr/0002 step 3, which found the Admin detail page over budget): the hard load only, nothing is changed.
  async J3({ page, run, target, role }) {
    await run.step('load-dao-detail', () => page.goto(`${BASE}/dao/${target}`));
    run.vitalsAfterLoad = await run.vitals();
    if (role === 'ADMIN') {
      await page.getByRole('heading', { level: 1 }).waitFor({ timeout: STEP_TIMEOUT_MS });
      return;
    }
    await run.step('consult-documents', async () => {
      await page.getByRole('tab', { name: /Détails de l'Appel d'Offres/i }).click();
      const buttons = page.getByRole('button', { name: /^Télécharger / });
      await buttons.first().waitFor({ timeout: STEP_TIMEOUT_MS });
      for (let i = 0; i < await buttons.count(); i++) {
        const dl = page.waitForEvent('download');
        await buttons.nth(i).click();
        await (await dl).delete().catch(() => {});
      }
      await page.getByRole('tab', { name: /Actions Contextuelles/i }).click();
    });
    await run.step('transmit-to-ce', async () => {
      await page.getByRole('button', { name: /Transmettre à la CE pour Validation/i }).click();
      await page.getByPlaceholder(/Ex: 05\/2025/).fill('07/2026');
      await page.getByRole('button', { name: /Confirmer et Transmettre/i }).click();
    });
  },
  // J4: ST uploads a document on an own draft DAO. (Downloads are timed in J3 consult-documents and in the k6 test:
// the ST draft view has no download list.)
  async J4({ page, run, target }) {
    await run.step('load-dao-detail', () => page.goto(`${BASE}/dao/${target}`));
    await run.step('upload-document', async () => {
      const dropzone = page.getByText(/Glissez-déposez ou cliquez pour téléverser/i);
      if (!(await dropzone.isVisible().catch(() => false))) {
        await page.getByRole('button', { name: /Ajouter de nouveaux documents/i }).click();
      }
      await page.locator('input[type="file"]').setInputFiles({ name: `perf-${Date.now()}.pdf`, mimeType: 'application/pdf', buffer: fs.readFileSync(PDF) });
      await page.getByRole('button', { name: /Téléverser tout/i }).click();
      await page.getByText(/téléversé.*avec succès/i).first().waitFor({ timeout: STEP_TIMEOUT_MS });
    });
  },
};

// Roles per journey and the project (/dao/[id] takes the project id) each repetition works on (deterministic picks from the perf DB).
function plan() {
  const smTargets = sql(`SELECT TOP ${REPS + 1} p.Id FROM Daos d JOIN Projects p ON p.Id = d.ProjectId
    JOIN Users u ON u.Email = '${USERS.SM}'
    JOIN UserProjectAccess a ON a.UserId = u.Id AND a.DirectionId = p.DirectionId AND (a.DivisionId IS NULL OR a.DivisionId = p.DivisionId)
    WHERE d.Stage = 'VALIDATION_SM' ORDER BY d.Id`);  // within the SM's UserProjectAccess scope
  const stTargets = sql(`SELECT TOP ${REPS + 1} p.Id FROM Daos d JOIN Projects p ON p.Id = d.ProjectId
    JOIN Users u ON u.Email = '${USERS.ST}' AND u.Id = p.InitiatorId
    WHERE d.Stage = 'ELABORATION' ORDER BY d.Id`);
  return [
    ...['ADMIN', 'SM', 'ST'].map(role => ({ journey: 'J1', role })),
    ...['ADMIN', 'SM', 'ST'].map(role => ({ journey: 'J2', role })),
    { journey: 'J3', role: 'ADMIN', targets: smTargets },
    { journey: 'J3', role: 'SM', targets: smTargets },
    { journey: 'J4', role: 'ST', targets: stTargets },
  ].filter(p => JOURNEYS.includes(p.journey) && (!ROLES || ROLES.includes(p.role)));
}

const browser = await chromium.launch({ args: ['--enable-precise-memory-info'] });
const tokens = {};
for (const [role, email] of Object.entries(USERS)) tokens[role] = await apiLogin(email);

for (const p of plan()) {
  // rep 0 is a discarded warm-up (JIT, connection pools, Next.js route compilation caches)
  for (let rep = 0; rep <= REPS; rep++) {
    const target = p.targets?.[rep];
    if (p.targets && !target) { console.warn(`${p.journey}/${p.role}: no target DAO for rep ${rep}`); break; }
    const context = await browser.newContext(p.journey === 'J1' ? {} : { storageState: storageState(tokens[p.role]) });
    if (FLAGS) await context.addInitScript(flags => { window.__SIGAO_FLAGS__ = flags; }, FLAGS);
    await context.addInitScript(OBSERVERS);
    const page = await context.newPage();
    const run = new Run(page, `${p.journey}-${p.role}`);
    const tracePath = path.join(outDir, `${p.journey}-${p.role}.trace.json`);
    if (rep === 1) await browser.startTracing(page, { path: tracePath, screenshots: true });
    const t0 = new Date().toISOString();
    let error = null;
    try {
      await journeys[p.journey]({ page, run, email: USERS[p.role], role: p.role, target });
    } catch (e) {
      error = String(e.message ?? e);
      await page.screenshot({ path: path.join(outDir, `${p.journey}-${p.role}-${rep}.error.png`) }).catch(() => {});
    }
    const vitals = await run.vitals().catch(() => null);
    if (rep === 1) {
      await browser.stopTracing();
      fs.writeFileSync(`${tracePath}.gz`, zlib.gzipSync(fs.readFileSync(tracePath)));
      fs.unlinkSync(tracePath);
    }
    const result = { journey: p.journey, role: p.role, rep, warmup: rep === 0, flags: FLAGS, target: target ?? null, startedAt: t0,
      error, steps: run.steps, vitalsAfterLoad: run.vitalsAfterLoad ?? null, vitals, requests: run.requests.sort((a, b) => a.start - b.start) };
    fs.writeFileSync(path.join(outDir, `${p.journey}-${p.role}-${rep}.json`), JSON.stringify(result, null, 1));
    console.log(`${p.journey} ${p.role} rep ${rep}: ${error ? 'ERROR ' + error.split('\n')[0] : run.steps.map(s => `${s.name}=${s.ms}ms`).join(' ')}`);
    await context.close();
  }
}
await browser.close();
