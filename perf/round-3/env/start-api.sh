#!/usr/bin/env bash
# Start the Release API for round-3 measurements, as the Perf stage in azure-pipelines.yml does.
# Usage: perf/round-3/env/start-api.sh [v2=0|1] [db=SIGAO_DB_PERF_R3]
#   v2=1 sets DocumentManagement:DossierV2Enabled=true (Documents du DAO v2; the production default is off).
# Build first: dotnet build sigao.api.csproj -c Release. Runs in the foreground (start it in the background).
set -euo pipefail
api_root="$(cd "$(dirname "$0")/../../.." && pwd)"
V2="${1:-1}"
DB="${2:-SIGAO_DB_PERF_R3}"
[ "$V2" = 1 ] && v2_flag=true || v2_flag=false
# Production refuses the committed Jwt:SecretKey (audit SEC-02): a throwaway key per run
jwt="$(node -e 'console.log(require("crypto").randomBytes(48).toString("base64"))')"
docs="$(cygpath -w "$api_root/uploads/documents" 2>/dev/null || echo "$api_root/uploads/documents")"
echo "API: db=$DB DossierV2Enabled=$v2_flag commit=$(git -C "$api_root" rev-parse --short HEAD) trace=${TRACE_FILE:-off}"
# TRACE_FILE=<path>: compact-JSON log of every request and EF command, for scripts/summarize_api_trace.py (round 1's
# sigao-api-trace). Logging slows the API: never combine with timing runs.
trace=()
if [ -n "${TRACE_FILE:-}" ]; then
  trace=("--Serilog:WriteTo:1:Args:path=$(cygpath -w "$TRACE_FILE" 2>/dev/null || echo "$TRACE_FILE")"
         "--Serilog:WriteTo:1:Args:rollingInterval=Infinite"
         "--Serilog:WriteTo:1:Args:formatter=Serilog.Formatting.Compact.CompactJsonFormatter, Serilog.Formatting.Compact"
         "--Serilog:MinimumLevel:Override:Microsoft.EntityFrameworkCore.Database.Command=Information"
         "--Serilog:MinimumLevel:Override:Microsoft.AspNetCore.Hosting.Diagnostics=Information")
fi
exec dotnet run --project "$api_root/sigao.api.csproj" -c Release --no-build --no-launch-profile -- \
  --urls http://localhost:${PORT:-5011} --environment Production "--Jwt:SecretKey=$jwt" \
  "--ConnectionStrings:DefaultConnection=Server=.\\SQLEXPRESS01;Database=$DB;Trusted_Connection=True;TrustServerCertificate=True" \
  "--DocumentManagement:StoragePath=$docs" "--FileStorage:StoragePath=$docs" \
  "--DocumentManagement:DossierV2Enabled=$v2_flag" \
  "--Security:AuthRateLimitPerMinute=100000" "${trace[@]}"
# The auth rate limit (10/min per client IP, f1e57bd) is lifted: every journey browser and k6 VU logs in from this
# one machine's IP, which real users never share. It throttles logins only; no measured request goes through it.
