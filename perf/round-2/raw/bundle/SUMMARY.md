# Bundle composition, round-2 baseline

Build: SIGAO-3 `856c347`, `NEXT_PUBLIC_DAO_DOCUMENTS_V2=0 npm run build` (forced off over `.env.local`'s `1`, because
the production default is off: neither pipeline nor `appsettings` sets it). Full output: `next-build-output.txt`.

## J5 rule: preview libraries out of every first load — **met**

`preview-libs-placement.txt` scans every chunk listed in `.next/app-build-manifest.json` (first load) and every chunk
on disk:

| Library | Where | Size (raw, uncompressed) | In any first load? |
|---|---|---|---|
| `pdfjs-dist` | lazy chunks `9b0008ae.*.js` and `7787.*.js` | 325 + 155 kB | no |
| `docx-preview` | lazy chunk `1605.*.js` (contains `renderAsync`) | 165 kB | no |
| pdf.js worker | `public/pdf.worker.min.mjs`, fetched by the worker | 1.4 MB | no |

The 12 kB `40-*.js`, shared by every route, matched a loose "docx" search only because it holds the Office MIME types
from `file-kinds.ts`; it contains no library code.

## Round-1 bundle budgets (`scripts/perf/budgets.json`): **3 routes over** (`check-bundle.txt`)

| Route | First Load JS | Budget | Over by |
|---|---:|---:|---:|
| `/dashboard` | 217.9 kB | 210 kB | **+7.9 kB** |
| `/profile` | 142.7 kB | 140 kB | **+2.7 kB** |
| `/dao/[id]` | 162.6 kB | 160 kB | **+2.6 kB** |

All other routes are within budget. The budgets were set at the end of round 1 (+5 %), so these routes grew by more
than 5 % since 2026-10-31. Cause not yet investigated (Phase 2); none of it is the preview libraries.
Shared first-load JS: 103 kB (same as round 1).
