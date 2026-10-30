#!/usr/bin/env bash
# One comparable measurement: 30 s warm-up, then 50 VUs for 180 s (165 s plateau) with the resource monitor.
# Run on a freshly rebuilt DB (datagen/run.sh) and a freshly restarted API so every run starts the same way.
# Usage: PERF_PASSWORD=... perf/load/bench50.sh <label>   → perf/raw/load/<label>/SUMMARY.md
set -euo pipefail
cd "$(dirname "$0")"
out="../raw/load/$1"; rm -rf "$out"; mkdir -p "$out"
K6="${K6:-/c/Program Files/k6/k6.exe}"
STEPS=5 STEP_S=30 "$K6" run --quiet k6-stepped.js > /dev/null 2>&1            # warm-up (JIT, plan cache, pools)
./monitor.sh "$out" 200 &
STEPS=50 STEP_S=180 "$K6" run --quiet --out "csv=$out/k6.csv.gz" k6-stepped.js > "$out/k6-stdout.txt" 2>&1   # PER_VIEW_DATA=1 in the environment models ADR 0002 step 1
wait
STEPS=50 python -I ../scripts/summarize_k6.py "$out" > /dev/null
sed -n '5,7p' "$out/SUMMARY.md"
