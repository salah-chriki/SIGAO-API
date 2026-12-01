#!/usr/bin/env bash
# One round-2 journey set on a fresh database: rebuild SIGAO_DB_PERF_R2, start the Release API (Documents v2 off or
# on), run perf/scripts/journeys.mjs, stop the API. The web production server (npm run start in SIGAO-3, built with
# NEXT_PUBLIC_DAO_DOCUMENTS_V2=0) must already be listening on :3000; v2 reaches the browser through FLAGS.
# Usage: perf/round-2/env/run-journeys.sh <label> <v2=0|1> [reps=5] [journeys=J1,J2,J3,J4]
# Needs perf/.perf.env (PERF_PASSWORD=...). Output: perf/round-2/raw/journeys/<label>/
set -euo pipefail
perf="$(cd "$(dirname "$0")/../.." && pwd)"
api_root="$(cd "$perf/.." && pwd)"
LABEL="$1"; V2="$2"; REPS="${3:-5}"; JOURNEYS="${4:-J1,J2,J3,J4}"
out="$perf/round-2/raw/journeys/$LABEL"
mkdir -p "$out"
set -a; . "$perf/.perf.env"; set +a

stop_api() {  # whatever listens on :5010
  local pid
  pid="$(netstat -ano | awk '$2 ~ /:5010$/ && $4 == "LISTENING" {print $5; exit}')"
  [ -n "$pid" ] && taskkill //PID "$pid" //F >/dev/null 2>&1 || true
}

stop_api
echo "== rebuild SIGAO_DB_PERF_R2"
TARGET_DB=SIGAO_DB_PERF_R2 "$perf/datagen/run.sh" > "$out/datagen.txt" 2>&1

echo "== start API (v2=$V2)"
# TRACE=1: also log every request and EF command to $out/api-trace.jsonl (slower API: not a timing run)
[ "${TRACE:-0}" = 1 ] && export TRACE_FILE="$out/api-trace.jsonl" && rm -f "$TRACE_FILE"
"$perf/round-2/env/start-api.sh" "$V2" > "$out/api.log" 2>&1 &
trap stop_api EXIT
curl -s -o /dev/null --retry 60 --retry-connrefused --retry-delay 2 http://localhost:5010/api/directions
curl -s -o /dev/null --retry 30 --retry-connrefused --retry-delay 2 http://localhost:3000/login

flags=""
[ "$V2" = 1 ] && flags='{"DAO_DOCUMENTS_V2":true}'
{
  echo "label=$LABEL v2=$V2 reps=$REPS journeys=$JOURNEYS"
  echo "api=$(git -C "$api_root" rev-parse --short HEAD) web=$(git -C "$api_root/../SIGAO-3" rev-parse --short HEAD)"
  echo "started=$(date -u +%FT%TZ)"
} > "$out/RUN.txt"
echo "== journeys"
PERF_DB=SIGAO_DB_PERF_R2 OUT_DIR="$perf/round-2/raw/journeys" FLAGS="$flags" \
  node "$perf/scripts/journeys.mjs" "$LABEL" "$REPS" "$JOURNEYS" 2>&1 | tee "$out/console.txt"
echo "finished=$(date -u +%FT%TZ)" >> "$out/RUN.txt"
