"""Where the renderer main thread's JavaScript time goes, from the V8 CPU samples (Profile / ProfileChunk events) in a
Chrome trace written by journeys.mjs. Round 2, Phase 2.

Reports self time per function (url:line:col, minified names as they are) and, for every sample, the innermost frame
from an app chunk (anything under /_next/static/chunks/app/ or a non-framework chunk), so time React spends running
app code is attributed to that code. Optional [from_ms to_ms] limits samples to a window of the trace.

Usage: python cpu_profile_breakdown.py <trace.json.gz> [from_ms to_ms]
"""
import collections
import gzip
import json
import sys


def main(src, t_from=None, t_to=None):
    with gzip.open(src, "rt", encoding="utf-8") as f:
        raw = json.load(f)
    events = raw["traceEvents"] if isinstance(raw, dict) else raw
    nodes, samples, deltas, start = {}, [], [], None
    for e in events:
        if e.get("name") == "Profile":
            start = e["args"]["data"]["startTime"]
        elif e.get("name") == "ProfileChunk":
            data = e["args"]["data"]
            prof = data.get("cpuProfile", {})
            for n in prof.get("nodes", []):
                nodes[n["id"]] = n
            samples += prof.get("samples", [])
            deltas += data.get("timeDeltas", [])
    parent = {}
    for n in nodes.values():
        for c in n.get("children", []):
            parent[c] = n["id"]
    for n in nodes.values():
        if "parent" in n:
            parent[n["id"]] = n["parent"]
    t0 = min(e["ts"] for e in events if e.get("ts") and e.get("ph") != "M")

    def label(nid):
        cf = nodes[nid]["callFrame"]
        url = cf.get("url", "").split("/_next/static/")[-1]
        return f"{cf.get('functionName') or '(anonymous)'} @ {url}:{cf.get('lineNumber', -1) + 1}:{cf.get('columnNumber', -1) + 1}"

    def is_app(nid):
        url = nodes[nid]["callFrame"].get("url", "")
        return "/chunks/app/" in url or ("/chunks/" in url and not any(x in url for x in ("framework", "main-", "webpack", "polyfill", "1255-", "4bd1b696-")))

    self_ms, app_ms = collections.Counter(), collections.Counter()
    t = start
    total = 0.0
    for sid, dt in zip(samples, deltas):
        t += dt
        rel = (t - t0) / 1000
        if t_from is not None and not (t_from <= rel <= t_to):
            continue
        name = nodes[sid]["callFrame"].get("functionName", "")
        if name in ("(idle)", "(program)", "(garbage collector)"):
            if name == "(garbage collector)":
                self_ms["(garbage collector)"] += dt / 1000
            continue
        ms = dt / 1000
        total += ms
        self_ms[label(sid)] += ms
        n = sid
        while n is not None and not is_app(n):
            n = parent.get(n)
        app_ms[label(n) if n is not None else "(no app frame: framework/React only)"] += ms
    print(f"JS samples: {total:,.0f} ms" + (f" in [{t_from}, {t_to}] ms" if t_from is not None else ""))
    print("\n## Self time\n\n| ms | function |\n|---:|---|")
    for k, v in self_ms.most_common(15):
        print(f"| {v:,.0f} | `{k[:150]}` |")
    print("\n## Innermost app frame (React's work attributed to the app code it ran)\n\n| ms | app frame |\n|---:|---|")
    for k, v in app_ms.most_common(15):
        print(f"| {v:,.0f} | `{k[:150]}` |")


if __name__ == "__main__":
    a = sys.argv[1:]
    main(a[0], *(float(x) for x in a[1:3])) if len(a) > 1 else main(a[0])
