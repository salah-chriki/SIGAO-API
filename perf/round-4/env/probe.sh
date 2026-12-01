#!/usr/bin/env bash
# Round 4: unloaded latency and size of the GETs the web app makes, per role, timed with curl (round 3's
# Python probe measured urllib's slow chunked reads on multi-MB bodies, not the API: 20 s vs curl's 0.4 s).
# Usage: PERF_PASSWORD=... perf/round-4/env/probe.sh [reps=5] [filter] > out.md
set -uo pipefail
API="${API_URL:-http://localhost:5011/api}"
REPS="${1:-5}"; ONLY="${2:-}"
DB="${PERF_DB:-SIGAO_DB_PERF_R3}"
H1=9c7e818b-6532-42da-cf5b-ffd9a87cf1dc
declare -A USERS=([Admin]=admin@onssa.gov.ma [SM*]=perf.sm.0017@sigao.test [ST]=perf.st.0064@sigao.test [CE]=perf.ce.0008@sigao.test [SB]=perf.sb.0022@sigao.test)
COMMON=(auth/validate users projectMasters notifications/my-notifications notifications/my-notifications/feed alerts
  projects/kpis projects/dashboard-projects projects/pending-action-projects projects/recent-history
  "projects/summary?page=1&pageSize=25" projects/summary/facets)
PER=("projects/{id}/full" "documents/dao/{id}" "alerts?projectId={id}")
login() { curl -s -H 'Content-Type: application/json' -d "{\"email\":\"$1\",\"password\":\"$PERF_PASSWORD\"}" "$API/auth/login" | tr -d '\r\n' | sed -E 's/.*"token": *"([^"]+)".*/\1/'; }
a_project() { sqlcmd -S '.\SQLEXPRESS01' -E -C -d "$DB" -h -1 -W -Q "SET NOCOUNT ON; SELECT TOP 1 p.Id FROM Projects p JOIN Users u ON u.Email='$1' WHERE EXISTS (SELECT 1 FROM UserProjectAccess a WHERE a.UserId=u.Id AND a.DirectionId=p.DirectionId AND (a.DivisionId IS NULL OR a.DivisionId=p.DivisionId)) ORDER BY p.Id" | head -1 | tr -d '\r '; }
echo "API $API, DB $DB, curl, $REPS requests after one warm-up"; echo
echo "| endpoint | role | status | bytes | median ms (min–max) |"; echo "|---|---|---:|---:|---|"
for role in Admin 'SM*' ST CE SB; do
  email=${USERS[$role]}; tok=$(login "$email")
  if [ "$role" = Admin ] || [ "$role" = 'SM*' ]; then pid=$H1; else pid=$(a_project "$email"); fi
  paths=("${COMMON[@]}"); for p in "${PER[@]}"; do paths+=("${p//\{id\}/$pid}"); done
  for path in "${paths[@]}"; do
    [ -n "$ONLY" ] && [[ "$path" != *"$ONLY"* ]] && continue
    curl -s -o /dev/null -H "Authorization: Bearer $tok" "$API/$path"
    times=(); for _ in $(seq "$REPS"); do
      out=$(curl -s -o /dev/null -w '%{http_code} %{size_download} %{time_total}' -H "Authorization: Bearer $tok" "$API/$path")
      read -r code size t <<<"$out"; times+=("$(awk -v t="$t" 'BEGIN{printf "%d", t*1000}')")
    done
    sorted=($(printf '%s\n' "${times[@]}" | sort -n)); med=${sorted[$(( ${#sorted[@]} / 2 ))]}
    label=${path//$H1/H1}; label=${label//$pid/P}
    printf '| `%s` | %s | %s | %s | **%s** (%s–%s) |\n' "$label" "$role" "$code" "$(printf "%'d" "$size")" "$med" "${sorted[0]}" "${sorted[-1]}"
  done
done
