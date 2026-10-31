"""Comparison harness for ADR 0002 step 2: /projects/pending-action-projects vs the full /projects list.

The pending-actions widget reads id, name, stage, directionId, markets[].stage and markets[].contract.{signedByST,
budgetApproved}. For every user, the new endpoint must return exactly the /projects items in an action-producing
stage, in the same order, with those fields equal (markets in the same order).

Usage: PERF_PASSWORD=... python compare_pending_actions.py [out.md]
"""
import json
import os
import sys
import urllib.request

API = os.environ.get("API_URL", "http://localhost:5010/api")
USERS = ["admin@onssa.gov.ma", "perf.sm.0017@sigao.test", "perf.sm.0001@sigao.test", "perf.st.0064@sigao.test",
         "perf.ce.0008@sigao.test", "perf.sb.0022@sigao.test", "perf.sor.0020@sigao.test", "perf.tp.0020@sigao.test"]
STAGES = {"VALIDATION_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB", "CONTRACTING", "RECEPTION", "LIQUIDATION"}


def call(path, token=None, body=None):
    req = urllib.request.Request(f"{API}/{path}", data=json.dumps(body).encode() if body else None,
                                 method="POST" if body else "GET",
                                 headers={"Content-Type": "application/json", **({"Authorization": f"Bearer {token}"} if token else {})})
    with urllib.request.urlopen(req, timeout=300) as r:
        raw = r.read()
    return json.loads(raw), len(raw)


def slim(p):
    return {"id": p["id"], "name": p["name"], "stage": p["stage"], "directionId": p["directionId"],
            "markets": [{"id": m["id"], "stage": m["stage"],
                         "contract": {"signedByST": (m.get("contract") or {}).get("signedByST", False),
                                      "budgetApproved": (m.get("contract") or {}).get("budgetApproved")}}
                        for m in (p.get("markets") or [])]}


def main(out=None):
    lines = ["# Comparison harness — `/projects/pending-action-projects` vs `/projects`\n",
             "| user | projects in action stages | markets | `/projects` bytes | new endpoint bytes | result |",
             "|---|---:|---:|---:|---:|---|"]
    failures = 0
    for email in USERS:
        tok = call("auth/login", body={"email": email, "password": os.environ["PERF_PASSWORD"]})[0]["token"]
        full, full_bytes = call("projects", tok)
        got, got_bytes = call("projects/pending-action-projects", tok)
        expected = [slim(p) for p in full if p["stage"] in STAGES]
        ok = got == expected
        if not ok:
            failures += 1
            first = next((i for i, (a, b) in enumerate(zip(expected, got)) if a != b), min(len(expected), len(got)))
            detail = f"differs at item {first} (expected {len(expected)} items, got {len(got)})"
        else:
            detail = "identical"
        lines.append(f"| {email} | {len(expected):,} | {sum(len(p['markets']) for p in expected):,} | {full_bytes:,} | {got_bytes:,} | {detail} |")
    lines.append("")
    lines.append("**Result: " + ("no differences.**" if not failures else f"{failures} users differ.**"))
    text = "\n".join(lines)
    if out:
        open(out, "w", encoding="utf-8").write(text)
    print(text.encode("ascii", "replace").decode())
    sys.exit(1 if failures else 0)


if __name__ == "__main__":
    main(*sys.argv[1:2])
