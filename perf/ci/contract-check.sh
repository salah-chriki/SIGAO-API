#!/usr/bin/env bash
# Contract and equivalence checks (perf engagement Phase 7, perf/REPORT.md), against a running API on a freshly
# rebuilt SIGAO_DB_PERF (perf/datagen/run.sh; the reference hashes depend on the generated data):
#   1. the 152 pre-migration responses are unchanged (perf/contract/reference-index.json, perf/contract/README.md)
#   2. paged /projects/summary + /summary/facets == the /daos client rules over the unpaged summary (ADR 0002 step 1)
#   3. /projects/pending-action-projects == /projects filtered and projected (ADR 0002 step 2)
# Read-only apart from login stamps, which the snapshot blanks. Exit 1 if any check fails.
# Usage: PERF_PASSWORD=... perf/ci/contract-check.sh [out-dir]
set -uo pipefail
out="$(realpath -m "${1:-$(dirname "$0")/../raw/contract-ci}")"; rm -rf "$out"; mkdir -p "$out"
cd "$(dirname "$0")/.."
fail=0

echo "== 1. API contract (152 responses vs perf/contract/reference-index.json)"
python -I scripts/api_snapshot.py take "$out/snapshot" > "$out/snapshot.log" || fail=1
python -I scripts/api_snapshot.py check "$out/snapshot" contract/reference-index.json | tee "$out/contract.txt" | tail -5
[ "${PIPESTATUS[0]}" -eq 0 ] || fail=1

echo "== 2. paged summary vs the /daos rules"
python -I scripts/compare_summary_paged.py "$out/summary-paged.md" | tail -3
[ "${PIPESTATUS[0]}" -eq 0 ] || fail=1

echo "== 3. pending-action-projects vs /projects"
python -I scripts/compare_pending_actions.py "$out/pending-actions.md" | tail -3
[ "${PIPESTATUS[0]}" -eq 0 ] || fail=1

if [ "$fail" -eq 0 ]; then echo "contract checks: PASS"; else echo "contract checks: FAIL"; fi
exit "$fail"
