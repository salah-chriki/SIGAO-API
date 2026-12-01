"""Comparison harness for ADR 0002 step 4: /projects/dashboard-projects vs the full /projects list.

The role dashboards, ProjectCard and the "Mes taches" inbox read id, name, stage, directionId, divisionId,
initiatorName, dao.{title, stage, reference, expectedLaunchDate, estimatedBudget}, the number of dao.lots and
dao.revisions, history[].{timestamp, action, stage, actionDate, endDate} and
markets[].{id, stage, contract.{signedByST, signedByHolder, marketApproved, budgetApproved}}.
For every user, the new endpoint must return every /projects item, in the same order, with those fields equal
(lots and history in the same order; revisions, which neither endpoint orders, as sorted ids).

The API test DashboardProjectsTests checks the same on the test database; this runs it on the perf data (5,000
projects) and reports the payload sizes.

Usage: PERF_PASSWORD=... python compare_dashboard_projects.py [out.md]
"""
import json
import os
import sys
import urllib.request

API = os.environ.get("API_URL", "http://localhost:5010/api")
USERS = ["admin@onssa.gov.ma", "perf.sm.0017@sigao.test", "perf.sm.0001@sigao.test", "perf.st.0064@sigao.test",
         "perf.ce.0008@sigao.test", "perf.sb.0022@sigao.test", "perf.sor.0020@sigao.test", "perf.tp.0020@sigao.test"]


def call(path, token=None, body=None):
    req = urllib.request.Request(f"{API}/{path}", data=json.dumps(body).encode() if body else None,
                                 method="POST" if body else "GET",
                                 headers={"Content-Type": "application/json", **({"Authorization": f"Bearer {token}"} if token else {})})
    with urllib.request.urlopen(req, timeout=300) as r:
        raw = r.read()
    return json.loads(raw), len(raw)


def slim(p):
    dao = p.get("dao") or {}
    return {
        "id": p["id"], "name": p["name"], "stage": p["stage"], "directionId": p["directionId"],
        "divisionId": p["divisionId"], "initiatorName": p.get("initiatorName"),
        "dao": {"title": dao.get("title"), "stage": dao.get("stage"), "reference": dao.get("reference"),
                "expectedLaunchDate": dao.get("expectedLaunchDate"), "estimatedBudget": dao.get("estimatedBudget"),
                "lots": [l["id"] for l in dao.get("lots") or []],
                "revisions": sorted(r["id"] for r in dao.get("revisions") or [])},
        "history": [{k: h.get(k) for k in ("timestamp", "action", "stage", "actionDate", "endDate")}
                    for h in p.get("history") or []],
        "markets": [{"id": m["id"], "stage": m["stage"],
                     "contract": {k: (m.get("contract") or {}).get(k)
                                  for k in ("signedByST", "signedByHolder", "marketApproved", "budgetApproved")}}
                    for m in p.get("markets") or []],
    }


def main(out=None):
    lines = ["# Comparison harness — `/projects/dashboard-projects` vs `/projects`\n",
             "| user | projects | history entries | markets | `/projects` bytes | new endpoint bytes | result |",
             "|---|---:|---:|---:|---:|---:|---|"]
    failures = 0
    for email in USERS:
        tok = call("auth/login", body={"email": email, "password": os.environ["PERF_PASSWORD"]})[0]["token"]
        full, full_bytes = call("projects", tok)
        got, got_bytes = call("projects/dashboard-projects", tok)
        expected = [slim(p) for p in full]
        actual = [slim(p) for p in got]
        extra = sorted({k for p in got for k in p} - {"id", "name", "stage", "directionId", "divisionId",
                                                       "initiatorName", "dao", "history", "markets"})
        ok = actual == expected and not extra
        if not ok:
            failures += 1
            first = next((i for i, (a, b) in enumerate(zip(expected, actual)) if a != b), min(len(expected), len(actual)))
            detail = f"differs at item {first} (expected {len(expected)} items, got {len(actual)})" + (f"; extra fields {extra}" if extra else "")
        else:
            detail = "identical"
        lines.append(f"| {email} | {len(expected):,} | {sum(len(p['history']) for p in expected):,} | "
                     f"{sum(len(p['markets']) for p in expected):,} | {full_bytes:,} | {got_bytes:,} | {detail} |")
    lines.append("")
    lines.append("**Result: " + ("no differences.**" if not failures else f"{failures} users differ.**"))
    text = "\n".join(lines)
    if out:
        open(out, "w", encoding="utf-8").write(text)
    print(text.encode("ascii", "replace").decode())
    sys.exit(1 if failures else 0)


if __name__ == "__main__":
    main(*sys.argv[1:2])
