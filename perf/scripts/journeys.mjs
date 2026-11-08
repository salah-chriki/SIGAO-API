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
  // J5 (round 2) author: most own draft DAOs (13); perf.st.0064 has only the 6 drafts J4 consumes
  ST_AUTHOR: 'perf.st.0043@sigao.test',
};
const DOCX = path.join(webDir, 'e2e/fixtures/files/dossier-v2/cps.docx');
const DOCX_REPLACEMENT = path.join(webDir, 'e2e/fixtures/files/dossier-v2/note.docx');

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
// OUT_DIR: parent of the per-label folders (round 2: perf/round-2/raw/journeys); default is round 1's
const outDir = path.join(process.env.OUT_DIR ? path.resolve(process.env.OUT_DIR) : path.join(perfDir, 'raw/journeys'), label);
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
    this.page = page; this.name = name; this.steps = []; this.marks = []; this.inflight = new Set();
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
    // Round 2, Phase 3 (D1): opening the project filter mounts its full option list (2,658 for Admin) since the fix
    // renders it only while open. Added last so the earlier steps are unchanged; its interaction is recorded as a
    // mark and also counts in the run's INP.
    const before = await page.evaluate(() => Object.keys(window.__perf.interactions));
    await run.step('open-project-filter', async () => {
      await page.getByRole('combobox', { name: 'Projet' }).click();
      await page.getByRole('option').first().waitFor({ timeout: STEP_TIMEOUT_MS });
    });
    await page.waitForTimeout(500); // Event Timing entries arrive after the next paint
    const opened = await page.evaluate(seen => Object.entries(window.__perf.interactions)
      .filter(([id]) => !seen.includes(id)).map(([, i]) => i.duration), before);
    run.marks.push({ kind: 'interaction', name: 'open-project-filter', size: 'max', ms: Math.max(0, ...opened) });
    await page.keyboard.press('Escape');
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
      // Since the reworked DAO page (SIGAO-3 9f1be49): the "Documents à consulter" panel next to the actions, one
      // "Consulter : <name>" button per required document; a click downloads it and relabels it "Ouvrir à nouveau".
      // Round 1 clicked "Télécharger …" in the old "Détails de l'Appel d'Offres" tab (3 documents then, 4 now).
      const pending = page.getByRole('button', { name: /^Consulter : / });
      await pending.first().waitFor({ timeout: STEP_TIMEOUT_MS });
      let left;
      while ((left = await pending.count()) > 0) {
        const dl = page.waitForEvent('download');
        await pending.first().click();
        await (await dl).delete().catch(() => {});
        await page.waitForFunction(n => document.querySelectorAll('[aria-label^="Consulter : "]').length < n,
          left, { timeout: STEP_TIMEOUT_MS });
      }
    });
    await run.step('transmit-to-ce', async () => {
      await page.getByRole('button', { name: /Transmettre (à la|au) CE pour Validation/i }).click();
      // References are unique since UniqueReferences (SIGAO-API 2026-11-01): one per run, format number/year
      await page.getByPlaceholder(/Ex: 05\/2025/).fill(`${70000 + Math.floor(Math.random() * 29999)}/2026`);
      // Confirm stays disabled until the debounced (400 ms) reference check answers. Wait for it per animation frame:
      // a plain click() on a disabled button retries with back-off and added ~450 ms of harness time (round 2, set A).
      await page.waitForFunction(() => {
        const b = [...document.querySelectorAll('button')].find(x => /Confirmer et Transmettre/i.test(x.textContent));
        return b && !b.disabled;
      }, null, { polling: 'raf', timeout: STEP_TIMEOUT_MS });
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

// J5 (round 2): "Documents du DAO" v2. Needs the browser flag (FLAGS='{"DAO_DOCUMENTS_V2":true}') and the API started
// with DocumentManagement:DossierV2Enabled=true (round-2/env/start-api.sh 1). Besides the usual steps, records
// marks = click → content painted, the J5 budget metric (≤ 1.0 s for a 1 MB PDF): for a PDF the validator must read,
// the dialog adds "enregistré comme lu" exactly when page 1 has been drawn (PdfPreview → onRendered); for DOCX,
// docx-preview's output (.docx-wrapper) once renderAsync has resolved. The step times also include the "read"
// record request that follows, so they are longer than the marks.
async function timedPaint(run, page, click, painted, mark) {
  const t0 = performance.now();
  await click();
  await painted();
  run.marks.push({ ...mark, ms: Math.round(performance.now() - t0) });
}
journeys.J5 = async function J5({ page, run, target, role }) {
  await run.step('load-dao-detail', () => page.goto(`${BASE}/dao/${target}`));
  run.vitalsAfterLoad = await run.vitals();
  const section = page.locator('[data-testid="dao-documents-v2"]');
  if (role === 'SM') {
    // Validator: read every required document in the "Dossier" tab
    await run.step('open-dossier-tab', async () => {
      await page.getByRole('tab', { name: /^Dossier$/ }).click();
      await section.waitFor({ timeout: STEP_TIMEOUT_MS });
    });
    const toRead = section.getByRole('button', { name: /^Lire / });
    await toRead.first().waitFor({ timeout: STEP_TIMEOUT_MS });
    let left, i = 0;
    while ((left = await toRead.count()) > 0) {
      const name = (await toRead.first().getAttribute('aria-label')).replace(/^Lire /, '');
      const dialog = page.getByRole('dialog');
      let size = null;
      await run.step(`read-${i}`, () => timedPaint(run, page,
        () => toRead.first().click(),
        async () => {
          await dialog.getByText(/enregistré comme lu/).waitFor({ timeout: STEP_TIMEOUT_MS });
          size = (await dialog.locator('p').first().innerText()).match(/·\s*([\d,.]+\s*[KM]o)/)?.[1] ?? null;
        },
        { kind: 'pdf-read', name, size, index: i }));
      run.marks[run.marks.length - 1].size = size;
      await run.step(`close-${i}`, async () => {
        await page.keyboard.press('Escape');
        await dialog.waitFor({ state: 'hidden', timeout: STEP_TIMEOUT_MS });
        await page.waitForFunction(n => document.querySelectorAll('[data-testid="dao-documents-v2"] button[aria-label^="Lire "]').length < n,
          left, { timeout: STEP_TIMEOUT_MS });
      });
      i++;
    }
    return;
  }
  // Author (ST): add the CPS as a DOCX, preview it, replace its file
  await section.waitFor({ timeout: STEP_TIMEOUT_MS });
  await run.step('upload-docx', async () => {
    const chooser = page.waitForEvent('filechooser');
    await section.getByRole('button', { name: /^Ajouter le CPS/ }).click();
    await (await chooser).setFiles(DOCX);
    await section.getByRole('button', { name: 'Aperçu : cps.docx' }).waitFor({ timeout: STEP_TIMEOUT_MS });
  });
  const dialog = page.getByRole('dialog');
  await run.step('preview-docx', () => timedPaint(run, page,
    () => section.getByRole('button', { name: 'Aperçu : cps.docx' }).click(),
    () => dialog.locator('.docx-wrapper').first().waitFor({ timeout: STEP_TIMEOUT_MS }),
    { kind: 'docx-preview', name: 'cps.docx', size: `${Math.round(fs.statSync(DOCX).size / 1024)} Ko` }));
  await run.step('close-preview', async () => {
    await page.keyboard.press('Escape');
    await dialog.waitFor({ state: 'hidden', timeout: STEP_TIMEOUT_MS });
  });
  await run.step('replace-file', async () => {
    await section.getByRole('button', { name: 'Autres actions : cps.docx' }).click();
    const chooser = page.waitForEvent('filechooser');
    const replaced = page.waitForResponse(r => /\/replace-file$/.test(new URL(r.url()).pathname), { timeout: STEP_TIMEOUT_MS });
    await page.getByRole('menuitem', { name: /Remplacer le fichier/ }).click();
    await (await chooser).setFiles(DOCX_REPLACEMENT);
    const res = await replaced;
    if (!res.ok()) throw new Error(`replace-file ${res.status()}`);
    await section.getByText(/Remplacement…/).waitFor({ state: 'hidden', timeout: STEP_TIMEOUT_MS });
  });
};

// RSC Flight rows are "<id>:<json>"; the projectMasters action's payload is one row holding the array of masters.
async function capProjectMasters(context, n) {
  await context.route('**/*', async route => {
    const req = route.request();
    if (req.method() !== 'POST' || !('next-action' in req.headers()) || !/"projectMasters"/.test(req.postData() ?? '')) {
      return route.fallback();
    }
    const res = await route.fetch();
    let capped = 0;
    const body = (await res.text()).split('\n').map(line => {
      const m = line.match(/^(\w+):(\[.*\])$/);
      if (!m) return line;
      try {
        const rows = JSON.parse(m[2]);
        if (Array.isArray(rows) && rows.length > n && rows[0] && typeof rows[0] === 'object' && 'title' in rows[0]) {
          capped = rows.length;
          return `${m[1]}:${JSON.stringify(rows.slice(0, n))}`;
        }
      } catch { /* not JSON */ }
      return line;
    }).join('\n');
    if (!capped) console.warn('CAP_PROJECT_MASTERS: no project-master array found in the action response');
    await route.fulfill({ response: res, body });
  });
}

// Roles per journey and the project (/dao/[id] takes the project id) each repetition works on (deterministic picks from the perf DB).
function plan() {
  const smTargets = sql(`SELECT TOP ${REPS + 1} p.Id FROM Daos d JOIN Projects p ON p.Id = d.ProjectId
    JOIN Users u ON u.Email = '${USERS.SM}'
    JOIN UserProjectAccess a ON a.UserId = u.Id AND a.DirectionId = p.DirectionId AND (a.DivisionId IS NULL OR a.DivisionId = p.DivisionId)
    WHERE d.Stage = 'VALIDATION_SM' ORDER BY d.Id`);  // within the SM's UserProjectAccess scope
  const stTargets = sql(`SELECT TOP ${REPS + 1} p.Id FROM Daos d JOIN Projects p ON p.Id = d.ProjectId
    JOIN Users u ON u.Email = '${USERS.ST}' AND u.Id = p.InitiatorId
    WHERE d.Stage = 'ELABORATION' ORDER BY d.Id`);
  // J5 targets come from the other end of the id order, so they never overlap J3's (which J3 moves on a stage)
  const j5SmTargets = JOURNEYS.includes('J5') ? sql(`SELECT TOP ${REPS + 1} p.Id FROM Daos d JOIN Projects p ON p.Id = d.ProjectId
    JOIN Users u ON u.Email = '${USERS.SM}'
    JOIN UserProjectAccess a ON a.UserId = u.Id AND a.DirectionId = p.DirectionId AND (a.DivisionId IS NULL OR a.DivisionId = p.DivisionId)
    WHERE d.Stage = 'VALIDATION_SM'
      AND EXISTS (SELECT 1 FROM Documents x WHERE x.DocumentableId IN (p.Id, d.Id) AND x.Url LIKE '%sample-1m%')
    ORDER BY d.Id DESC`) : [];
  const j5StTargets = JOURNEYS.includes('J5') ? sql(`SELECT TOP ${REPS + 1} p.Id FROM Daos d JOIN Projects p ON p.Id = d.ProjectId
    JOIN Users u ON u.Email = '${USERS.ST_AUTHOR}' AND u.Id = p.InitiatorId
    WHERE d.Stage = 'ELABORATION'
      AND NOT EXISTS (SELECT 1 FROM Documents x WHERE x.DocumentableId IN (p.Id, d.Id) AND x.Name LIKE '%.docx')
    ORDER BY d.Id DESC`) : [];
  return [
    ...['ADMIN', 'SM', 'ST'].map(role => ({ journey: 'J1', role })),
    ...['ADMIN', 'SM', 'ST'].map(role => ({ journey: 'J2', role })),
    { journey: 'J3', role: 'ADMIN', targets: smTargets },
    { journey: 'J3', role: 'SM', targets: smTargets },
    { journey: 'J4', role: 'ST', targets: stTargets },
    { journey: 'J5', role: 'SM', targets: j5SmTargets },
    { journey: 'J5', role: 'ST_AUTHOR', targets: j5StTargets },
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
    // Diagnosis experiment (round 2, Phase 2), no app change: CAP_PROJECT_MASTERS=n keeps the first n project masters
    // in the projectMasters Server Action's response, i.e. n options in /daos' project filter instead of every one.
    if (process.env.CAP_PROJECT_MASTERS) await capProjectMasters(context, Number(process.env.CAP_PROJECT_MASTERS));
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
      error, steps: run.steps, marks: run.marks, vitalsAfterLoad: run.vitalsAfterLoad ?? null, vitals, requests: run.requests.sort((a, b) => a.start - b.start) };
    fs.writeFileSync(path.join(outDir, `${p.journey}-${p.role}-${rep}.json`), JSON.stringify(result, null, 1));
    console.log(`${p.journey} ${p.role} rep ${rep}: ${error ? 'ERROR ' + error.split('\n')[0] : run.steps.map(s => `${s.name}=${s.ms}ms`).join(' ')}`);
    await context.close();
  }
}
await browser.close();
