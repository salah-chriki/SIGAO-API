// Stepped load test of the .NET API with the call mix the browser journeys produce (perf/raw/journeys/baseline).
//
// Each VU is one logged-in user (role mix below) that loops: pick a page, issue that page's API calls
// in the order and concurrency the browser does, think 3 s ± 1 s. VUs step 1 → 100; every request is
// tagged with its step so summarize_k6.py can report latency/throughput per step and find the knee.
//
// The Next.js Server Action hop is NOT in this path (k6 calls the API directly); its cost is measured
// separately by the browser journeys.
//
// Usage: PERF_PASSWORD=... k6 run --out csv=../raw/load/<label>/k6.csv.gz k6-stepped.js
import http from 'k6/http';
import exec from 'k6/execution';
import { check, sleep } from 'k6';
import { SharedArray } from 'k6/data';

const API = __ENV.API_URL || 'http://localhost:5010/api';
const PASSWORD = __ENV.PERF_PASSWORD;
const STEP_S = Number(__ENV.STEP_S || 90);       // 15 s ramp + 75 s plateau per step
const STEPS = (__ENV.STEPS || '1,5,10,20,35,50,75,100').split(',').map(Number);

const users = new SharedArray('users', () => JSON.parse(open('./users.json')));

// Role mix per 50 VUs: ST 25, SM 6, CE 6, SB 4, SOR 4, TP 4, Admin 1 (VU 25, 75, ...)
const ROLE_CYCLE = [].concat(
  Array(25).fill('ST'), Array(6).fill('SM'), Array(6).fill('CE'),
  Array(4).fill('SB'), Array(4).fill('SOR'), Array(4).fill('TP'), ['ADMIN'],
);
ROLE_CYCLE.splice(24, 0, ROLE_CYCLE.pop()); // put ADMIN at position 25 so it appears from the 35-VU step

export const options = {
  scenarios: {
    stepped: {
      executor: 'ramping-vus',
      startVUs: 0,
      stages: STEPS.flatMap(t => [{ duration: '15s', target: t }, { duration: `${STEP_S - 15}s`, target: t }]),
      gracefulRampDown: '10s',
    },
  },
  setupTimeout: '300s',
  // Same page/think-time sequence every run: unseeded, run-to-run p95 at 50 VUs spread 365–672 ms
  // depending on how often the Admin VU drew its 121 MB pages (perf/raw/load/head-noise-*).
  randomSeed: Number(__ENV.SEED || 1),
  summaryTrendStats: ['med', 'p(95)', 'p(99)', 'max'],
  discardResponseBodies: true,
  thresholds: budgetThresholds(),
};

// BUDGET=1: fail the run (k6 exit code 99) when the 50-VU step breaks the Phase 0 budget (perf/PHASE0.md): p95
// ≤ 300 ms over all calls and per endpoint, and no failed requests. Two endpoints hold a ratchet at their current
// level instead (perf/REPORT.md); lower them when they're fixed, never raise them:
// - `projects` (≈ 300–360 ms with PER_VIEW_DATA=1): the role dashboards still load the full list, until ADR 0002 step 4;
// - `recent-history` (195–316 ms over 6 runs): only the Admin VU calls it, so its p95 is one of ~12 samples and
//   crossed 300 ms in 1 of 6 runs.
function budgetThresholds() {
  if (__ENV.BUDGET !== '1') return {};
  const step = STEPS.indexOf(50);
  if (step < 0) throw new Error('BUDGET=1 needs a 50-VU step in STEPS');
  const endpoints = ['validate', 'password-status', 'directions', 'divisions', 'users', 'projectMasters', 'my-notifications',
    'kpis', 'documents-by-dao', 'download'].concat(__ENV.PER_VIEW_DATA === '1'
    ? ['summary-page', 'summary-facets', 'pending-action-projects', 'project-full'] : ['summary']);
  const t = {
    [`http_req_duration{step:${step}}`]: ['p(95)<=300'],
    [`http_req_failed{step:${step}}`]: ['rate==0'],
    [`http_req_duration{step:${step},name:projects}`]: ['p(95)<=400'],
    [`http_req_duration{step:${step},name:recent-history}`]: ['p(95)<=400'],
  };
  for (const name of endpoints) t[`http_req_duration{step:${step},name:${name}}`] = ['p(95)<=300'];
  return t;
}

function login(email) {
  const r = http.post(`${API}/auth/login`, JSON.stringify({ email, password: PASSWORD }),
    { headers: { 'Content-Type': 'application/json' }, responseType: 'text', tags: { name: 'setup-login' } });
  if (r.status !== 200) throw new Error(`login ${email}: ${r.status}`);
  return r.json('token');
}

// One token per VU slot, logged in up front so logins are not part of the measured mix.
export function setup() {
  const maxVus = Math.max(...STEPS);
  const byRole = {};
  for (const u of users) (byRole[u.role] = byRole[u.role] || []).push(u);
  const slots = [];
  const used = {};
  for (let vu = 1; vu <= maxVus; vu++) {
    const role = ROLE_CYCLE[(vu - 1) % ROLE_CYCLE.length];
    if (role === 'ADMIN') {
      slots.push({ role, email: 'admin@onssa.gov.ma', projects: users[0].projects, token: login('admin@onssa.gov.ma') });
      continue;
    }
    const i = used[role] = (used[role] || 0) + 1;
    const u = byRole[role][(i - 1) % byRole[role].length];
    slots.push({ role, email: u.email, projects: u.projects, token: login(u.email) });
  }
  return { slots };
}

function stepTag() {
  return String(Math.min(STEPS.length - 1, Math.floor(exec.instance.currentTestRunDuration / 1000 / STEP_S)));
}

function get(slot, path, name) {
  return { method: 'GET', url: `${API}/${path}`, params: {
    headers: { Authorization: `Bearer ${slot.token}` }, tags: { name, role: slot.role, step: stepTag() }, timeout: '120s' } };
}

function run(batch) {
  const res = http.batch(batch);
  for (const r of res) check(r, { 'status 2xx': x => x.status >= 200 && x.status < 300 });
}

// Hard page load bootstrap, as observed: validate → password-status → directions → divisions → users →
// projects, then projectMasters ∥ notifications. Sequential calls are sequential here too.
// PER_VIEW_DATA=1 models ADR 0002 steps 1-3: the /daos page view, the Admin dashboard and the detail page (the
// role dashboards load the same data either way: with the flag, they fetch the project list themselves instead of
// at start-up). PER_VIEW_STEPS=2 leaves out step 3, to compare with the step 2 runs (perf/migration/STEP3.md).
const PER_VIEW_DATA = __ENV.PER_VIEW_DATA === '1';
const PER_VIEW_STEP3 = PER_VIEW_DATA && Number(__ENV.PER_VIEW_STEPS || 3) >= 3;

function bootstrap(slot, withProjects = true) {
  for (const [p, n] of [['auth/validate', 'validate'], ['auth/password-status', 'password-status'],
                        ['directions', 'directions'], ['divisions', 'divisions'], ['users', 'users'], ['projects', 'projects']]) {
    if (p === 'projects' && !withProjects) continue;
    run([get(slot, p, n)]);
  }
  run([get(slot, 'projectMasters', 'projectMasters'), get(slot, 'notifications/my-notifications', 'my-notifications')]);
}

const pages = {
  dashboard(slot) {
    if (PER_VIEW_DATA && slot.role === 'ADMIN') {
      // perf/adr/0002 step 2: the Admin dashboard doesn't read the project list; its widget gets a slim one
      bootstrap(slot, false);
      run([get(slot, 'projects/kpis', 'kpis')]);
      run([get(slot, 'projects/recent-history', 'recent-history')]);
      run([get(slot, 'projects/pending-action-projects', 'pending-action-projects')]);
      return;
    }
    bootstrap(slot);
    if (slot.role === 'ADMIN') {
      run([get(slot, 'projects/kpis', 'kpis')]);
      run([get(slot, 'projects/recent-history', 'recent-history')]);
    }
  },
  daos(slot) {
    if (PER_VIEW_DATA) {
      // perf/adr/0002 step 1: no project list at start-up on a hard load; one page of the summary + facets
      bootstrap(slot, false);
      run([get(slot, 'auth/password-status', 'password-status'),
           get(slot, 'projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=50', 'summary-page'),
           get(slot, 'projects/summary/facets', 'summary-facets')]);
      return;
    }
    bootstrap(slot);
    run([get(slot, 'auth/password-status', 'password-status'), get(slot, 'projects/summary', 'summary')]);
  },
  detail(slot) {
    const pid = slot.projects[Math.floor(Math.random() * slot.projects.length)];
    if (PER_VIEW_STEP3) {
      // perf/adr/0002 step 3: the page fetches its project, not the list (password-status and the project overlap)
      bootstrap(slot, false);
      run([get(slot, 'auth/password-status', 'password-status'), get(slot, `projects/${pid}/full`, 'project-full')]);
    } else {
      bootstrap(slot);
      run([get(slot, 'auth/password-status', 'password-status')]);
    }
    const docs = http.get(`${API}/documents/dao/${pid}`, {
      headers: { Authorization: `Bearer ${slot.token}` }, responseType: 'text',
      tags: { name: 'documents-by-dao', role: slot.role, step: stepTag() } });
    check(docs, { 'status 2xx': x => x.status >= 200 && x.status < 300 });
    // Reviewers consult (download) the documents on about half their visits
    if (slot.role !== 'ST' && Math.random() < 0.5 && docs.status === 200) {
      let list = [];
      try { const body = docs.json(); list = Array.isArray(body) ? body : (body.data || body.documents || []); } catch (_) { /* empty */ }
      for (const d of list.slice(0, 3)) run([get(slot, `documents/${d.id}/download`, 'download')]);
    }
  },
};
const PAGE_MIX = ['dashboard', 'dashboard', 'dashboard', 'daos', 'daos', 'daos', 'daos', 'detail', 'detail', 'detail'];

export default function (data) {
  const slot = data.slots[(exec.vu.idInTest - 1) % data.slots.length];
  pages[PAGE_MIX[Math.floor(Math.random() * PAGE_MIX.length)]](slot);
  sleep(2 + Math.random() * 2);
}
