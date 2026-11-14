#!/usr/bin/env bash
# Round 4: run a built API (dll) for A/B timing next to start-api.sh's. Usage: start-dll.sh <dir-with-sigao.api.dll> [port=5013] [db]
set -euo pipefail
api_root="$(cd "$(dirname "$0")/../../.." && pwd)"
DIR="$1"; PORT="${2:-5013}"; DB="${3:-SIGAO_DB_PERF_R3}"
jwt="$(node -e 'console.log(require("crypto").randomBytes(48).toString("base64"))')"
docs="$(cygpath -w "$api_root/uploads/documents" 2>/dev/null || echo "$api_root/uploads/documents")"
cd "$api_root"   # content root: appsettings.json
exec dotnet "$DIR/sigao.api.dll" --urls http://localhost:$PORT --environment Production "--Jwt:SecretKey=$jwt" \
  "--ConnectionStrings:DefaultConnection=Server=.\SQLEXPRESS01;Database=$DB;Trusted_Connection=True;TrustServerCertificate=True" \
  "--DocumentManagement:StoragePath=$docs" "--FileStorage:StoragePath=$docs" "--DocumentManagement:DossierV2Enabled=true" \
  "--Security:AuthRateLimitPerMinute=100000"
