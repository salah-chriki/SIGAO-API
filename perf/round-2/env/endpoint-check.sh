#!/usr/bin/env bash
# Unloaded timing of one endpoint per role plus the SQL memory grant of its statements (round 2, Phase 3 checks).
# Needs the API on :5010 (env/start-api.sh) and perf/.perf.env.
# Usage: perf/round-2/env/endpoint-check.sh <endpoint, e.g. projects/recent-history> <sql text filter> [reps=20] > out.md
set -euo pipefail
perf="$(cd "$(dirname "$0")/../.." && pwd)"
set -a; . "$perf/.perf.env"; set +a
EP="$1"; LIKE="$2"; REPS="${3:-20}"
API="${API_URL:-http://localhost:5010/api}"
sqlcmd -S '.\SQLEXPRESS01' -E -C -Q "DBCC FREEPROCCACHE WITH NO_INFOMSGS" > /dev/null   # grants of this check only
echo "# \`GET /api/$EP\` unloaded, $REPS sequential requests per role after one warm-up"
echo
echo "| role | status | bytes | ms median (min–max) |"
echo "|---|---:|---:|---|"
for spec in "ADMIN:admin@onssa.gov.ma" "SM:perf.sm.0017@sigao.test" "ST:perf.st.0064@sigao.test" "CE:perf.ce.0001@sigao.test"; do
  role="${spec%%:*}"; email="${spec#*:}"
  T=$(curl -s -X POST "$API/auth/login" -H 'Content-Type: application/json' \
      -d "{\"email\":\"$email\",\"password\":\"$PERF_PASSWORD\"}" | python -I -c "import sys,json; print(json.load(sys.stdin)['token'])")
  curl -s -o /dev/null -H "Authorization: Bearer $T" "$API/$EP"
  times=()
  for _ in $(seq 1 "$REPS"); do
    read -r code size t < <(curl -s -o /dev/null -H "Authorization: Bearer $T" -w "%{http_code} %{size_download} %{time_total}\n" "$API/$EP")
    times+=("$(python -I -c "print(round($t*1000))")")
  done
  sorted=$(printf '%s\n' "${times[@]}" | sort -n)
  echo "| $role | $code | $size | $(echo "$sorted" | sed -n "$(( (REPS + 1) / 2 ))p") ($(echo "$sorted" | head -1)–$(echo "$sorted" | tail -1)) |"
done
echo
echo "## SQL statements matching \`$LIKE\` (since this check started)"
echo
echo '```'
sqlcmd -S '.\SQLEXPRESS01' -E -C -d SIGAO_DB_PERF_R2 -s '|' -W -Q "SET NOCOUNT ON; SELECT qs.execution_count AS execs, qs.max_grant_kb AS max_grant_kb, qs.max_used_grant_kb AS max_used_kb, qs.total_elapsed_time/qs.execution_count/1000 AS avg_ms, qs.total_logical_reads/qs.execution_count AS avg_reads, LEFT(REPLACE(REPLACE(SUBSTRING(st.text, qs.statement_start_offset/2+1, 4000),CHAR(13),' '),CHAR(10),' '),160) AS stmt FROM sys.dm_exec_query_stats qs CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) st WHERE st.text LIKE '%$LIKE%' AND st.text NOT LIKE '%dm_exec%' ORDER BY qs.total_elapsed_time DESC"
echo '```'
