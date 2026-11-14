#!/usr/bin/env bash
# Round 4 equivalence: the same GETs on the baseline (A) and candidate (B) APIs, every probe role, compared as parsed JSON
# (generatedAt blanked). Usage: PERF_PASSWORD=... compare.sh http://localhost:5011/api http://localhost:5013/api path...
set -uo pipefail
A="$1"; B="$2"; shift 2
out="${TMPDIR:-/tmp}/r4cmp"; mkdir -p "$out"
for email in admin@onssa.gov.ma perf.sm.0017@sigao.test perf.st.0064@sigao.test perf.ce.0008@sigao.test perf.sb.0022@sigao.test; do
  for api in "$A" "$B"; do
    tok=$(curl -s -H 'Content-Type: application/json' -d "{\"email\":\"$email\",\"password\":\"$PERF_PASSWORD\"}" "$api/auth/login" | tr -d '\r\n' | sed -E 's/.*"token": *"([^"]+)".*/\1/')
    tag=$([ "$api" = "$A" ] && echo A || echo B)
    for path in "$@"; do curl -s -H "Authorization: Bearer $tok" "$api/$path" > "$out/$tag-${email%%@*}-${path//[\/?=&]/_}.json"; done
  done
  for path in "$@"; do
    f="${email%%@*}-${path//[\/?=&]/_}.json"
    python -I -c '
import json,sys
def load(p):
    d=json.load(open(p,encoding="utf-8"))
    if isinstance(d,dict): d.pop("generatedAt",None)
    return d
a,b=load(sys.argv[1]),load(sys.argv[2])
if a==b: print("IDENTICAL", sys.argv[3]); sys.exit()
# same items, different order among ties?
key=lambda x: json.dumps(x,sort_keys=True)
if isinstance(a,list) and isinstance(b,list) and sorted(map(key,a))==sorted(map(key,b)): print("SAME SET, ORDER DIFFERS", sys.argv[3], len(a)); sys.exit()
print("DIFFERENT", sys.argv[3], type(a).__name__, len(a) if hasattr(a,"__len__") else "", len(b) if hasattr(b,"__len__") else "")
' "$out/A-$f" "$out/B-$f" "${email%%@*} $path"
  done
done
