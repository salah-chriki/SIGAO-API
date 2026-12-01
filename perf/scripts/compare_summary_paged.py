"""Comparison harness for ADR 0002 step 1: paged /projects/summary vs the /daos client rules.

For every user, fetches the unpaged summary (the old path's input) and, for a sample of filter combinations,
computes what the /daos page shows (rules: perf/contract/README.md, pinned by the SIGAO-3 characterization
tests). It then fetches the same filters from the paged endpoint (every page at pageSize 50, plus pageSize 0
as Export does) and diffs item by item. Also checks /summary/facets against the unpaged list.

Usage: PERF_PASSWORD=... python compare_summary_paged.py [out.md]
"""
import json
import os
import random
import sys
import urllib.parse
import urllib.request

API = os.environ.get("API_URL", "http://localhost:5010/api")
USERS = ["admin@onssa.gov.ma", "perf.sm.0017@sigao.test", "perf.sm.0001@sigao.test", "perf.st.0064@sigao.test",
         "perf.ce.0008@sigao.test", "perf.sb.0022@sigao.test", "perf.sor.0020@sigao.test", "perf.tp.0020@sigao.test"]
PAGE = 50


def call(path, token=None, body=None):
    req = urllib.request.Request(f"{API}/{path}", data=json.dumps(body).encode() if body else None,
                                 method="POST" if body else "GET",
                                 headers={"Content-Type": "application/json", **({"Authorization": f"Bearer {token}"} if token else {})})
    with urllib.request.urlopen(req, timeout=300) as r:
        return json.loads(r.read())


def client_filter(rows, f):
    """The /daos page rules (src/app/daos/page.tsx, old path)."""
    out = []
    for p in rows:
        if f.get("search"):
            s = f["search"].lower().strip()
            if s:
                name = p["name"].lower().find(s) >= 0
                ref = (p["dao"].get("reference") or "").lower().find(s) >= 0 if p["dao"].get("reference") is not None else False
                ini = (p["initiator"]["name"] or "").lower().find(s) >= 0
                if not (name or ref or ini):
                    continue
        if f.get("directionId", "all") != "all" and p["directionId"] != f["directionId"]:
            continue
        if f.get("stage", "all") != "all" and p["stage"] != f["stage"]:
            continue
        pm = f.get("projectMaster", "all")
        if pm != "all":
            if pm == "none":
                if p.get("projectMasterId"):
                    continue
            elif p.get("projectMasterId") != pm:
                continue
        out.append(p)
    return sorted(out, key=lambda p: p["createdAt"], reverse=True)  # stable, as Array.prototype.sort


def samples(rows, rnd):
    names = [p["name"] for p in rows] or [""]
    refs = [p["dao"]["reference"] for p in rows if p["dao"].get("reference")] or [""]
    inis = [p["initiator"]["name"] for p in rows] or [""]
    dirs = sorted({p["directionId"] for p in rows})
    stages = sorted({p["stage"] for p in rows})
    masters = sorted({p["projectMasterId"] for p in rows if p.get("projectMasterId")})
    combos = [{}, {"search": ""}, {"search": "   "}, {"search": "zzzz-no-match"}, {"projectMaster": "none"}]
    for _ in range(25):
        word = rnd.choice([rnd.choice(names), rnd.choice(refs), rnd.choice(inis)])
        if word:
            i = rnd.randrange(len(word)); frag = word[i:i + rnd.randint(2, 6)]
            frag = rnd.choice([frag, frag.upper(), f"  {frag} "])
        else:
            frag = ""
        c = {"search": frag}
        if dirs and rnd.random() < .4: c["directionId"] = rnd.choice(dirs + ["all"])
        if stages and rnd.random() < .4: c["stage"] = rnd.choice(stages + ["all"])
        if masters and rnd.random() < .3: c["projectMaster"] = rnd.choice(masters + ["all", "none"])
        combos.append(c)
    for d in dirs[:3]: combos.append({"directionId": d})
    for s in stages: combos.append({"stage": s})
    for m in masters[:3]: combos.append({"projectMaster": m})
    return combos


def paged(token, f):
    items, page, total = [], 1, None
    while True:
        qs = urllib.parse.urlencode({**f, "page": page, "pageSize": PAGE})
        r = call(f"projects/summary?{qs}", token)
        total = r["total"]
        items += r["items"]
        if len(items) >= total or not r["items"]:
            return items, total, page
        page += 1


def main(out=None):
    rnd = random.Random(42)
    lines = ["# Comparison harness — paged `/projects/summary` vs `/daos` client rules\n",
             "| user | combos | rows compared | pages fetched | mismatches |", "|---|---:|---:|---:|---:|"]
    failures = []
    for email in USERS:
        tok = call("auth/login", body={"email": email, "password": os.environ["PERF_PASSWORD"]})["token"]
        full = call("projects/summary", tok)
        facets = call("projects/summary/facets", tok)
        exp_f = {"directionIds": sorted({p["directionId"] for p in full}), "stages": sorted({p["stage"] for p in full}),
                 "projectMasterIds": sorted({p["projectMasterId"] for p in full if p.get("projectMasterId")})}
        if {k: sorted(v) for k, v in facets.items()} != exp_f:
            failures.append(f"{email}: facets {facets} != {exp_f}")
        combos = samples(full, rnd)
        rows = pages = mism = 0
        for f in combos:
            exp = client_filter(full, f)
            got, total, n = paged(tok, f)
            allrows = call("projects/summary?" + urllib.parse.urlencode({**f, "pageSize": 0}), tok)  # Export path
            beyond = call("projects/summary?" + urllib.parse.urlencode({**f, "page": n + 5, "pageSize": PAGE}), tok)
            pages += n
            rows += len(exp)
            for label, ok in [("items", got == exp), ("total", total == len(exp)), ("export", allrows["items"] == exp),
                              ("past-end page empty", beyond["items"] == [] and beyond["total"] == len(exp))]:
                if not ok:
                    mism += 1
                    failures.append(f"{email} {json.dumps(f, ensure_ascii=False)}: {label} differs "
                                    f"(expected {len(exp)} rows, got {len(got)} / total {total})")
        lines.append(f"| {email} | {len(combos)} | {rows:,} | {pages} | {mism} |")
    lines.append("")
    lines.append("**Result: " + ("no differences.**" if not failures else f"{len(failures)} differences:**"))
    lines += [f"- {x}" for x in failures[:50]]
    text = "\n".join(lines)
    if out:
        open(out, "w", encoding="utf-8").write(text)
    print(text.encode("ascii", "replace").decode())
    sys.exit(1 if failures else 0)


if __name__ == "__main__":
    main(*sys.argv[1:2])
