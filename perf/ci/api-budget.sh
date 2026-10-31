#!/usr/bin/env bash
# API latency budget (perf engagement Phase 7, perf/REPORT.md): bench50.sh's measurement with k6 thresholds.
# 30 s warm-up, then 50 VUs for DURATION_S (default 120 s) with the seeded page mix; fails (exit 99 from k6)
# when p95 > 300 ms overall or per endpoint, or any request fails (thresholds in load/k6-stepped.js, BUDGET=1).
# Run on a freshly rebuilt DB (datagen/run.sh) against the Release API (launch config sigao-api-bench).
# Usage: PERF_PASSWORD=... [PER_VIEW_DATA=1] perf/ci/api-budget.sh [out-dir]
set -euo pipefail
out="$(realpath -m "${1:-$(dirname "$0")/../raw/load/ci-budget}")"; rm -rf "$out"; mkdir -p "$out"
cd "$(dirname "$0")/../load"
K6="${K6:-/c/Program Files/k6/k6.exe}"
[ -x "$K6" ] || K6=k6
[ -f users.json ] || python -I export_users.py users.json
STEPS=5 STEP_S=30 "$K6" run --quiet k6-stepped.js > /dev/null 2>&1        # warm-up (JIT, plan cache, pools)
set +e
STEPS=50 STEP_S="${DURATION_S:-120}" BUDGET=1 "$K6" run --quiet --summary-export "$out/k6-summary.json" \
  k6-stepped.js > "$out/k6-stdout.txt" 2>&1
rc=$?
set -e
grep -B1 '✗' "$out/k6-stdout.txt" | grep -v '^--$' || true   # crossed thresholds, each under its metric
python -I - "$out/k6-summary.json" <<'EOF'
import json, sys
m = json.load(open(sys.argv[1], encoding="utf-8"))["metrics"]
rows = sorted((k, v) for k, v in m.items() if k.startswith("http_req_duration{") and "p(95)" in v)
print(f"{'submetric':<64} {'p95 ms':>8}")
for k, v in rows:
    print(f"{k:<64} {v['p(95)']:>8.0f}")
EOF
if [ "$rc" -eq 0 ]; then echo "API budget: PASS"; else echo "API budget: FAIL (k6 exit $rc)"; fi
exit "$rc"
