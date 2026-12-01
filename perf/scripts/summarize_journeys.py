"""Summarise journeys.mjs output into SUMMARY.md: per step median/p95/spread, vitals, and the
request waterfall of a representative run with sequential chains marked.

A request is "sequential" (→) when it started after another data request of the same step had
finished (within 30 ms), i.e. it plausibly waited for it; "∥" when it overlapped the previous one.

Usage: python summarize_journeys.py perf/raw/journeys/<label>
"""
import collections
import json
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).parent))
from stats import fmt, summary  # noqa: E402

BUDGET_MS = {"LCP": 2500, "INP": 200}


def kb(n):
    return "?" if n is None else (f"{n / 1048576:,.1f} MB" if n >= 1048576 else f"{n / 1024:,.1f} KB")


def waterfall(reqs):
    rows = []
    by_step = collections.defaultdict(list)
    for r in reqs:
        by_step[r["step"]].append(r)
    for step, rs in by_step.items():
        rs.sort(key=lambda r: r["start"])
        for i, r in enumerate(rs):
            prior = [p for p in rs[:i] if p["end"] <= r["start"] + 30]
            overlapping = [p for p in rs[:i] if p["end"] > r["start"] + 30]
            mark = "∥" if overlapping else ("→" if prior else "·")
            rows.append((step, mark, r))
    return rows


def critical_path_ms(reqs):
    """Longest chain of non-overlapping requests within each step (sum of their durations)."""
    best = {}
    for r in sorted(reqs, key=lambda r: r["end"]):
        dur = r["end"] - r["start"]
        prev = [best[id(p)] for p in reqs if p["end"] <= r["start"] + 30 and id(p) in best and p["step"] == r["step"]]
        best[id(r)] = dur + (max(prev) if prev else 0)
    return max(best.values()) if best else 0


def main(folder):
    folder = pathlib.Path(folder)
    runs = [json.loads(p.read_text(encoding="utf-8")) for p in sorted(folder.glob("J*-*.json"))]
    groups = collections.defaultdict(list)
    for r in runs:
        groups[(r["journey"], r["role"])].append(r)

    out = [f"# Journey baseline — `{folder.name}`\n",
           "Median / p95 over the measured repetitions (warm-up rep 0 excluded), with min, max and IQR.",
           "Step time = action start → last data request finished / skeleton gone. Fresh browser context per rep.\n"]
    for (j, role), rs in sorted(groups.items()):
        measured = [r for r in rs if not r["warmup"]]
        errors = [r for r in measured if r["error"]]
        ok = [r for r in measured if not r["error"]]
        out.append(f"## {j} — {role}\n")
        out.append(f"Runs: {len(ok)} ok, {len(errors)} failed.\n")
        for e in errors:
            out.append(f"- rep {e['rep']} failed: `{e['error'].splitlines()[0][:160]}`")
        steps = collections.defaultdict(list)
        for r in ok:
            for s in r["steps"]:
                steps[s["name"]].append(s["ms"])
        out.append("| step | median / p95 |\n|---|---|")
        for name, vals in steps.items():
            out.append(f"| {name} | {fmt(summary(vals))} |")
        load_vitals = [r.get("vitalsAfterLoad") or r.get("vitals") or {} for r in ok]
        end_vitals = [r.get("vitals") or {} for r in ok]
        out.append(f"| LCP (hard load) | {fmt(summary([v.get('lcp') for v in load_vitals]))} |")
        out.append(f"| INP (max interaction, whole run) | {fmt(summary([v.get('inp') for v in end_vitals]))} |")
        out.append(f"| long tasks (whole run) | {fmt(summary([v.get('longTaskMs') for v in end_vitals]))} |")
        out.append(f"| JS heap at end | {fmt(summary([v.get('heapMB') for v in end_vitals]), 'MB')} |")
        out.append(f"| data bytes per run | {fmt(summary([sum(q['bytes'] or 0 for q in r['requests']) // 1024 for r in ok]), 'KB')} |")
        out.append(f"| data requests per run | {fmt(summary([len(r['requests']) for r in ok]), '')} |")
        out.append(f"| request critical path | {fmt(summary([critical_path_ms(r['requests']) for r in ok]))} |\n")

        # J5 (round 2): click → content painted, pooled over every preview of the measured runs, per kind and size
        marks = collections.defaultdict(list)
        for r in ok:
            for m in r.get("marks") or []:
                marks[(m.get("kind"), m.get("size"))].append(m["ms"])
        if marks:
            out.append("| click → content painted | n | median / p95 |\n|---|---:|---|")
            for (kind, size), vals in sorted(marks.items(), key=lambda kv: (kv[0][0] or "", kv[0][1] or "")):
                out.append(f"| {kind}, {size} | {len(vals)} | {fmt(summary(vals))} |")
            out.append("")

        if ok:
            rep = sorted(ok, key=lambda r: sum(s["ms"] for s in r["steps"]))[len(ok) // 2]
            out.append(f"<details><summary>Waterfall of the median run (rep {rep['rep']}): · first, → sequential, ∥ parallel</summary>\n")
            out.append("| step | | request | status | size | start | end | ms |\n|---|---|---|---|---:|---:|---:|---:|")
            for step, mark, r in waterfall(rep["requests"]):
                out.append(f"| {step} | {mark} | `{r['method']} {r['path'][:90]}` | {r['status']} | {kb(r['bytes'])} | {r['start']} | {r['end']} | {r['end'] - r['start']} |")
            out.append("\n</details>\n")

    (folder / "SUMMARY.md").write_text("\n".join(out), encoding="utf-8")
    print(folder / "SUMMARY.md")


if __name__ == "__main__":
    main(sys.argv[1])
