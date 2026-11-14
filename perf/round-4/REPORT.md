# Round 4 — performance audit and fixes (2026-11-13)

Rounds 1–3 fixed the original full-graph loads, `/daos` paging and the big SQL memory grants. Round 3 stopped after
a baseline probe (`../round-3/raw-baseline-probe.md`). Since then the alert centre, server-side notifications and
documents v2 were added. This round measured the app as it is now, fixed the worst costs, and checked every change
for equivalence and with tests. Nothing is committed.

## Setup

- **Data:** `SIGAO_DB_PERF_R3` (round 3's generator + `heavy.sql`): 5,003 dossiers, 129,090 notifications (27,000 for
  `perf.sm.0017`), 117,113 history rows, 34,456 documents, 11,075 lots, 35,402 bids, 416 users.
- **API:** Release builds side by side on the same DB. Baseline on :5011 (`../round-3/env/start-api.sh`), candidate
  on :5013 (`env/start-dll.sh`, built with `-p:OutDir=<scratch>`).
- **Web:** a production build (`next build && next start`, :3100) of a scratch copy of SIGAO-3, pointed at the
  candidate API. The user's dev servers on :3000 / :5010 were not touched.
- **API timings:** `env/probe.sh`, curl, median of 5–9 calls after a warm-up, unloaded.
  - Round 3's Python probe reported a busy SM's `my-notifications` at a **19.8 s median**. That figure measured
    `urllib`'s slow reads of a 15 MB chunked body. curl gives 0.4 s for the same call. Large-body figures in
    `../round-3/raw-baseline-probe.md` are inflated the same way.
- **Browser timings:** `env/web-measure.mjs`, Playwright/Chromium, cold context per run, median of 3.
- **Equivalence:** `env/compare.sh` calls the same GETs on the baseline and the candidate for all 5 probe users and
  compares the parsed JSON.

Raw outputs are in `raw/`.

## Findings (by impact), and what was done

| # | Finding | Evidence (baseline) | Status |
|---|---|---|---|
| 1 | **The notification bell downloaded every notification ever received**, at sign-in, every 2 minutes, and on every focus/visibility change (both fire on returning to the tab, so 2 requests each time). It showed 30 of them and counted the unread ones. | busy SM: 15.0 MB JSON, 463 ms API, then parsed and re-encoded by Next.js and decoded in the browser | **Fixed** (API + web) |
| 2 | `my-notifications` loaded every notification as a tracked entity with its actor and project, then filtered by access in memory. | SM 463 ms | **Fixed** |
| 3 | "Mark all as read" loaded every unread notification and saved them one UPDATE each. | 27,000 rows for the busy SM | **Fixed** (one `ExecuteUpdate`) |
| 4 | Non-admin `projects/kpis` loaded the whole in-scope graph (projects, DAOs, lots, bids, history with users) to return 4 columns. Round 1 had left it as a known gap. | SB 236 ms, SM 155, ST/CE 74 | **Fixed** |
| 5 | `/alertes` rendered every alert at once. | Admin: 5,188 alerts, 3.5 s to show the list, 2.2 s of long tasks, 96k DOM nodes, 352 ms per search keystroke | **Fixed** (50 per group + "Afficher les N suivantes") |
| 6 | `alerts` for a viewer with more than 500 dossiers read the milestones, lot budgets and documents of **every** DAO at the relevant stages, not just the viewer's. | SB (689 dossiers): 422 ms for a 70 KB answer | **Fixed** (scope sub-select) |
| 7 | `alerts` for supervision scanned every access row for every dossier and role. | 5,000 × 4 × 407 checks for Admin | **Fixed** (hash lookups); small gain |
| 8 | The "à lire avant de valider" alert listed files in the order the query returned them, which had no ORDER BY. Which 3 of 4 files it named could change between calls. | seen while comparing builds | **Fixed** (alphabetical) |
| 9 | `alerts` (Admin) still took ~0.7 s. It rebuilds the whole dashboard dataset (117k history rows) and runs the rules for 5,000 dossiers on every call; the header button calls it every 2 min per open tab. | 716 ms, 4.3 MB | **Fixed** (30 s cache dropped by any write; user's decision) |
| 10 | `dashboard-projects` sends every history event of every dossier. The ST dashboard's project cards (stage journey) read the full history, so it can't simply be trimmed. | Admin 33 MB / 464 ms (not called by the Admin UI), SB 4.9 MB, SM 3.2 MB (2.15 MB of RSC in the browser) | **Open**: per-role history subsets, needs care |
| 11 | `pending-action-projects` (Admin) sends every CONTRACTING dossier's markets. | 7.2 MB / 355 ms | Open; within budget |
| 12 | `WriteIndented = true`: about 30 % of every JSON response is whitespace. | round 1 L5 | Not changed: round 1 measured no gain at loopback. Worth it only if the API and Next.js run on separate machines |
| 13 | The SQL Server plan cache on this Express instance is empty after each run, so `dm_exec_query_stats` can't be used for diagnosis. | — | Environment note |

## Results

### API (unloaded medians, ms; bytes unchanged unless shown)

| Endpoint | Role | Before | After |
|---|---|---:|---:|
| bell data (`my-notifications` → `my-notifications/feed`) | SM, 27k notifications | 463 ms, 15.0 MB | **24–52 ms, 18 KB** |
| | ST / CE / SB | 12–19 ms, 36–334 KB | **5–6 ms, ~20 KB** |
| `my-notifications` (full list, kept for compatibility) | SM | 406–463 | **154–185** |
| | ST / CE / SB | 11–18 | 10–17 (alternating A/B runs) |
| `projects/kpis` | SB | 236 | **30** |
| | SM | 155 | **21** |
| | ST, CE | 74 | **20** |
| `alerts` | SB | 422 | **235** |
| | ST / CE / SM | 69–117 | 71–112 (noise) |
| | Admin | 728 | 716 computed; **~40 ms** cached (30 s, dropped by any write) |

### Browser (production build)

| Page | Metric | Before | After |
|---|---|---:|---:|
| `/alertes`, Admin | list painted | 3,511 ms | **1,446 ms** |
| | long tasks during load | 2,183 ms | **66 ms** |
| | DOM nodes | 96,008 | **3,097** |
| | worst interaction while typing a search | 352 ms | **40 ms** |
| bell, busy SM | data per refresh (sign-in, every 2 min, each focus) | 15.0 MB JSON | **18 KB** |

The "before" browser figure for the bell is the API payload. The build measured already had the feed, so the old
Next.js re-encoding of 15 MB was not timed in the browser.

## Equivalence (`env/compare.sh`, 5 users)

- **Identical:** `projects/kpis` for every user, and `my-notifications` for every user but the busy SM.
- **Busy SM's `my-notifications`:** the same 26,204 notifications. Only the order among notifications with the same
  `CreatedAt` differs: ties are now broken by id, so the order is deterministic.
- **`alerts`:** identical, except the "à lire avant de valider" detail, where the file names are now alphabetical
  (finding 8). The baseline itself returned different subsets of files between a cold and a warm start.
- **Feed:** its items are the first N of `my-notifications`, field for field, and its counts equal the full list's.
  This is asserted by the new API test.

## Changes

### SIGAO-API

- `GET /api/notifications/my-notifications/feed?limit=30` (1–100): `{ items, total, unreadCount }`
  (`NotificationsController`, `NotificationService.GetFeedAsync`, `NotificationFeedDto`).
- `NotificationRepository.GetVisibleAsync`:
  - reads narrow rows, filters them by access in memory, then fetches full content only for the page;
  - the in-SQL access filter tried first got scan-per-row plans: an `IN (OPENJSON)` OR-ed with "no project" made
    ST/CE 4× slower.
- `MarkAllAsReadByUserAsync` is now one `ExecuteUpdateAsync`.
- `ProjectRepository.GetProjectsForKpisInScopeAsync` is one projection.
  - It keeps the old `DirectionId` quirk: the master's division's direction, only when that division is an in-scope
    project's division.
  - A project without a DAO no longer fails the request.
- `AlertService`:
  - scope sub-select for viewers above 500 dossiers (`IProjectRepository.GetAccessibleProjectIdsQueryAsync`);
  - access lookups as hash sets;
  - unread document names sorted.
- **Migration** `20261113230000_NotificationsUserCreatedAtIndex`:
  - `IX_Notifications_UserId_CreatedAt (UserId, CreatedAt DESC) INCLUDE (ProjectId, IsRead)` replaces
    `IX_Notifications_UserId`;
  - written by hand because `dotnet tool restore` fails on this machine (corrupt tool package); the snapshot was
    updated to match, and the test host's `Migrate()` accepts it;
  - applied to `SIGAO_DB_PERF_R3` only.
- Tests: `tests/.../Security/NotificationFeedTests.cs` (feed = head of the full list with its counts; clamp;
  mark-all-read).

### SIGAO-3

- `lib/data.ts` `getNotificationFeed`.
- The session bootstrap loads the feed.
- `stores/notification-store.ts`:
  - holds the latest notifications plus `total` / `unreadCount`;
  - requests made while one is in flight share it;
  - read state is updated locally;
  - a full array is still accepted.
- The popover's "30 most recent" notice uses `total`.
- `app/alertes/page.tsx`: 50 alerts per severity group, "Afficher les N suivantes (M restantes)", reset when a filter
  changes. The group counts stay complete.
- Tests: `stores/__tests__/notification-store.test.ts`; startup fixtures now serve the feed.

## Verification

- **API:** 195 / 195 tests pass (190 existing + 5 new).
- **Web vitest:** 935 / 937. The 2 failures are not from this round:
  - `design-tokens.arch` was already failing; none of the flagged lines are from this round;
  - `projects-cadres` paging timed out under the full-suite load and passes on its own.
- **eslint / tsc:** clean on the changed files.
- **Not run:** Playwright e2e.

## Before using this on the dev stack

- **The API on :5010 must be restarted** with this code. The web now calls `my-notifications/feed`; against the old
  API the bell shows "Les notifications n'ont pas pu être chargées".
- **Apply the migration** to `SIGAO_DB_RUN` (`dotnet ef database update`, once the tool restores) or run its SQL.
  The code works without the index; it is only slower for users with many notifications.

## Alert cache (added after the first report, on the user's decision)

`Services/AlertCache.cs`, a singleton, caches the full alert list (`GET /api/alerts` without `projectId`).
- **Key:** viewers who see every dossier (Admin, FunctionalAdmin) share one entry per role; everyone else has their
  own entry.
- **Lifetime:** `Alerts:CacheSeconds`, default 30, the web store's freshness; 0 turns it off.
- **Invalidation:** a middleware in `Program.cs` drops every entry when any non-GET request starts (login excepted),
  again in `Response.OnStarting`, and once more when it ends. The client that made a change therefore never gets
  alerts computed before it, and an answer computed while a write was running is never reused.
- **Sharing:** concurrent reads of one entry share a single computation (`Lazy`); a failure is not kept.
- **Not cached:** one dossier's alerts (`?projectId=`), which take 5–18 ms.
- **Limit:** the cache is per API instance. With several instances, another instance's write shows after at most
  30 s, which is the freshness the web already accepts.
- **Measured (Admin, perf DB):** computed 0.84–1.5 s, cached 40–55 ms (what remains is serialising 4.3 MB). The first
  call after a write recomputes, and so does the first call after expiry.
- **Tests:** `Projects/AlertCacheTests.cs`: a hit until a write; `?projectId=` never cached; expiry, invalidation,
  shared computation, failures not kept. The API suite passes 195/195 with the cache on.

## Open items (need a decision)

1. **`dashboard-projects` history.**
   - The ST/SOR/TP cards need the full stage journey.
   - The SM/CE/SB dashboards need only a few actions.
   - A per-role history subset would cut SB 4.9 MB / SM 3.2 MB substantially, but each view's reads must be
     inventoried first.
2. **Compact JSON** (finding 12), if the API and Next.js are deployed on different hosts.

## Follow-up (2026-11-14): compression and dashboard history

- **Response compression** (Program.cs): Brotli/gzip at "Fastest" for the default MIME types (JSON, text), never for
  `/api/auth` (BREACH). Tests: `Security/CompressionTests.cs`.
- **`dashboard-projects` history** (open item 1, closed): `Utilities/DashboardHistory.Keep` sends only the events the
  views fed by that list read (inbox `lastActivity` / `latestOf`, CE dashboard's latest decision, the cards' compact
  tracker). Same rule for every role, so no per-role subset was needed. The alert centre still reads the full history.
  Tests: `Projects/DashboardHistoryTests.cs` (5,000 random histories, C# ports of the web reads give identical
  answers) and `DashboardProjectsTests` (slim list = full list trimmed).
- **Reference-data cache: not added.** `users` / `projectMasters` / `directions` take 2–27 ms (table above) and are
  scoped per viewer; compression already shrinks Admin `projectMasters` (2.2 MB).

Measured on SIGAO_DB_PERF_R3 (serialised as the API does; Brotli at Fastest):

| role | events before → after | JSON before → after | after, Brotli |
|---|--:|--:|--:|
| Admin (5,003 dossiers) | 117,113 → 42,058 | 32.8 MB → 16.8 MB | **1.75 MB** (16 ms) |
| SB (689) | 18,332 → 5,674 | 4.95 MB → 2.26 MB | **235 KB** |
| SM (429) | 12,220 → 3,513 | 3.23 MB → 1.39 MB | **144 KB** |
| ST / CE (260) | 6,112 → 2,161 | 1.72 MB → 0.87 MB | **91 KB** |
