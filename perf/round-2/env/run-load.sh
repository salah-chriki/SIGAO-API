#!/usr/bin/env bash
# One round-2 load measurement on a fresh database and a freshly started API (Documents v2 off, the production
# default), with round 1's tools (load/k6-stepped.js, load/monitor.sh, scripts/summarize_k6.py).
# Usage: perf/round-2/env/run-load.sh <mode> <label>
#   stepped  1 → 100 VUs, 90 s per step, resource monitor: the load curve and its knee
#   bench    30 s warm-up, then 50 VUs for 180 s with the monitor (one comparable sample; repeat for the noise band)
#   flame    30 s warm-up, then 50 VUs for 150 s; dotnet-trace samples the API for 60 s of the plateau
# Needs perf/.perf.env (PERF_PASSWORD=...). Output: perf/round-2/raw/load/<label>/
set -euo pipefail
perf="$(cd "$(dirname "$0")/../.." && pwd)"
api_root="$(cd "$perf/.." && pwd)"
MODE="$1"; LABEL="$2"
out="$perf/round-2/raw/load/$LABEL"
rm -rf "$out"; mkdir -p "$out"
out_win="$(cygpath -w "$out")"
K6="${K6:-/c/Program Files/k6/k6.exe}"
set -a; . "$perf/.perf.env"; set +a

stop_api() {
  local pid
  pid="$(netstat -ano | awk '$2 ~ /:5010$/ && $4 == "LISTENING" {print $5; exit}')"
  [ -n "$pid" ] && taskkill //PID "$pid" //F >/dev/null 2>&1 || true
}
stop_api
dotnet build-server shutdown >/dev/null 2>&1 || true
TARGET_DB=SIGAO_DB_PERF_R2 "$perf/datagen/run.sh" > "$out/datagen.txt" 2>&1
"$perf/round-2/env/start-api.sh" 0 > "$out/api.log" 2>&1 &
trap stop_api EXIT
curl -s -o /dev/null --retry 60 --retry-connrefused --retry-delay 2 http://localhost:5010/api/directions
python -I "$perf/load/export_users.py" "$perf/load/users.json" '.\SQLEXPRESS01' SIGAO_DB_PERF_R2 > /dev/null
{
  echo "mode=$MODE label=$LABEL"
  echo "api=$(git -C "$api_root" rev-parse --short HEAD) web=$(git -C "$api_root/../SIGAO-3" rev-parse --short HEAD) k6=$("$K6" version | head -1)"
  echo "started=$(date -u +%FT%TZ)"
} > "$out/RUN.txt"

cd "$perf/load"
case "$MODE" in
  stepped)
    # STEPS (optional, k6-stepped.js's variable) extends the curve, e.g. STEPS=100,150,200,300,400,600 when 100 VUs
    # shows no knee. Monitor: 90 s per step + setup (one BCrypt login per VU slot); it outlives the run slightly.
    export STEPS="${STEPS:-1,5,10,20,35,50,75,100}"
    n_steps=$(( $(tr -cd ',' <<< "$STEPS" | wc -c) + 1 ))
    echo "steps=$STEPS" >> "$out/RUN.txt"
    ./monitor.sh "$out" $(( n_steps * 90 + 180 )) &
    mon=$!
    "$K6" run --quiet --out "csv=$out_win\\k6.csv.gz" k6-stepped.js > "$out/k6-stdout.txt" 2>&1 || echo "k6 exit $?" >> "$out/RUN.txt"
    wait $mon
    python -I "$perf/scripts/summarize_k6.py" "$out" > /dev/null
    ;;
  bench)
    STEPS=5 STEP_S=30 "$K6" run --quiet k6-stepped.js > /dev/null 2>&1    # warm-up (JIT, plan cache, pools)
    ./monitor.sh "$out" 200 &
    mon=$!
    STEPS=50 STEP_S=180 BUDGET=1 "$K6" run --quiet --out "csv=$out_win\\k6.csv.gz" k6-stepped.js > "$out/k6-stdout.txt" 2>&1 \
      || echo "k6 exit $? (99 = a budget threshold failed)" >> "$out/RUN.txt"
    wait $mon
    STEPS=50 python -I "$perf/scripts/summarize_k6.py" "$out" > /dev/null
    ;;
  flame)
    STEPS=5 STEP_S=30 "$K6" run --quiet k6-stepped.js > /dev/null 2>&1
    STEPS=50 STEP_S=150 "$K6" run --quiet k6-stepped.js > "$out/k6-stdout.txt" 2>&1 &
    k6pid=$!
    sleep 60   # past setup and the 15 s ramp, into the plateau
    api_pid="$(netstat -ano | awk '$2 ~ /:5010$/ && $4 == "LISTENING" {print $5; exit}')"
    dotnet-trace collect --process-id "$api_pid" --profile dotnet-sampled-thread-time --duration 00:00:01:00 \
      --format Speedscope --output "$out_win\\api-50vu.nettrace" > "$out/dotnet-trace.txt" 2>&1
    wait $k6pid || true
    python -I "$perf/scripts/flame_summary.py" "$out/api-50vu.speedscope.json" "$out/HOTSPOTS.md"
    gzip -f "$out/api-50vu.speedscope.json"
    ;;
  *) echo "unknown mode $MODE" >&2; exit 2 ;;
esac
echo "finished=$(date -u +%FT%TZ)" >> "$out/RUN.txt"
