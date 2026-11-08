#!/usr/bin/env bash
# Response size and server time of each bootstrap / journey endpoint, per role, straight from the API
# (the browser cannot report sizes of streamed Server Action responses).
# Usage: PERF_PASSWORD=... perf/scripts/api_payloads.sh > perf/raw/api-payloads.md
set -euo pipefail
API="${API_URL:-http://localhost:5010/api}"
REPS="${REPS:-5}"

token() {
  curl -s -X POST "$API/auth/login" -H 'Content-Type: application/json' \
    -d "{\"email\":\"$1\",\"password\":\"$PERF_PASSWORD\"}" | python -I -c "import sys,json; print(json.load(sys.stdin)['token'])"
}

echo "# API payloads per role"
echo
echo "Direct calls to the .NET API (no Next.js hop), $REPS sequential repetitions after one warm-up. Time = curl total, median (min–max)."
echo
echo "| role | endpoint | status | bytes | time ms median (min–max) |"
echo "|---|---|---:|---:|---|"
for spec in "ADMIN:admin@onssa.gov.ma" "SM:perf.sm.0017@sigao.test" "ST:perf.st.0064@sigao.test" "CE:perf.ce.0001@sigao.test"; do
  role="${spec%%:*}"; email="${spec#*:}"
  T=$(token "$email")
  # round 2: + the per-view endpoints the pages call since ADR 0002 (projects stays: /reports still reads it)
  for ep in auth/validate auth/password-status directions divisions users projects projectMasters \
            notifications/my-notifications notifications/my-notifications/unread projects/summary projects/kpis projects/recent-history \
            projects/dashboard-projects projects/pending-action-projects \
            "projects/summary?directionId=all&stage=all&projectMaster=all&page=1&pageSize=20" projects/summary/facets; do
    curl -s -o /dev/null -H "Authorization: Bearer $T" "$API/$ep"   # warm-up
    times=()
    for _ in $(seq 1 "$REPS"); do
      read -r code size t < <(curl -s -o /dev/null -H "Authorization: Bearer $T" -w "%{http_code} %{size_download} %{time_total}\n" "$API/$ep")
      times+=("$(python -I -c "print(round($t*1000))")")
    done
    sorted=$(printf '%s\n' "${times[@]}" | sort -n)
    med=$(echo "$sorted" | sed -n "$(( (REPS + 1) / 2 ))p"); lo=$(echo "$sorted" | head -1); hi=$(echo "$sorted" | tail -1)
    echo "| $role | \`GET /api/$ep\` | $code | $(printf "%'d" "$size") | $med ($lo–$hi) |"
  done
done
