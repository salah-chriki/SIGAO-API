"""Compare two journey runs (journeys.mjs output folders) step by step against the Phase 0 budgets.

A change counts as real only if the two runs' [min, max] ranges don't overlap; otherwise it is "≈"
(within run-to-run noise).

Usage: python compare_journeys.py <before-dir> <after-dir> [out.md]
"""
import collections
import json
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).parent))
from stats import summary  # noqa: E402

BUDGET = {"LCP": 2500, "INP": 200}


def load(folder):
    runs = collections.defaultdict(list)
    for p in pathlib.Path(folder).glob("J*-*-*.json"):
        r = json.loads(p.read_text(encoding="utf-8"))
        if not r["warmup"] and not r["error"]:
            runs[(r["journey"], r["role"])].append(r)
    return runs


def metrics(runs):
    m = collections.defaultdict(list)
    for r in runs:
        for s in r["steps"]:
            m[s["name"]].append(s["ms"])
        load_v = r.get("vitalsAfterLoad") or r.get("vitals") or {}
        m["LCP"].append(load_v.get("lcp"))
        m["INP"].append((r.get("vitals") or {}).get("inp"))
    return m


def verdict(a, b):
    if a["n"] == 0 or b["n"] == 0:
        return ""
    if b["max"] < a["min"]:
        return f"**−{a['median'] - b['median']:,}**"
    if b["min"] > a["max"]:
        return f"+{b['median'] - a['median']:,} (worse)"
    return "≈"


def main(before, after, out=None):
    A, B = load(before), load(after)
    lines = [f"# Journeys: `{pathlib.Path(before).name}` → `{pathlib.Path(after).name}`\n",
             "Median / p95 in ms over the measured repetitions. Change = difference of medians, counted only when "
             "the two runs' ranges don't overlap; ≈ = within noise.\n",
             "| journey | role | metric | before | after | change | budget |", "|---|---|---|---:|---:|---|---|"]
    for key in sorted(set(A) | set(B)):
        ma, mb = metrics(A.get(key, [])), metrics(B.get(key, []))
        for name in list(dict.fromkeys(list(ma) + list(mb))):
            sa, sb = summary(ma.get(name, [])), summary(mb.get(name, []))
            if sa["n"] == 0 and sb["n"] == 0:
                continue
            fmt = lambda s: f"{s['median']:,} / {s['p95']:,}" if s["n"] else "–"
            budget = ""
            if name in BUDGET and sb["n"]:
                budget = "✅" if sb["p95"] <= BUDGET[name] else f"❌ > {BUDGET[name]:,}"
            lines.append(f"| {key[0]} | {key[1]} | {name} | {fmt(sa)} | {fmt(sb)} | {verdict(sa, sb)} | {budget} |")
    text = "\n".join(lines)
    if out:
        pathlib.Path(out).write_text(text, encoding="utf-8")
    print(text)


if __name__ == "__main__":
    main(*sys.argv[1:4])
