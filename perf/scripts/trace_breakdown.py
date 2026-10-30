"""Per-hop breakdown of a Chrome performance trace written by journeys.mjs (*.trace.json.gz).

For every data request (Server Action POST or /api/*): queued→sent, sent→first byte (server time incl.
the Next.js hop and the API behind it), first byte→finished (download/streaming), bytes on the wire.
For the renderer main thread: long tasks (> 50 ms) with their dominant activity, so time spent parsing
/ deserialising / rendering after the data arrived can be put on the same timeline.

Usage: python trace_breakdown.py <trace.json.gz> [out.md]
"""
import collections
import gzip
import json
import pathlib
import sys


def main(src, out=None):
    with gzip.open(src, "rt", encoding="utf-8") as f:
        raw = json.load(f)
    events = raw["traceEvents"] if isinstance(raw, dict) else raw

    # renderer main thread of the page = thread named CrRendererMain with the most events
    names = {(e["pid"], e["tid"]): e["args"]["name"] for e in events if e.get("ph") == "M" and e.get("name") == "thread_name"}
    counts = collections.Counter((e.get("pid"), e.get("tid")) for e in events)
    main_thread = max((k for k, v in names.items() if v == "CrRendererMain"), key=lambda k: counts[k])

    reqs = {}
    for e in events:
        n, a = e.get("name"), (e.get("args") or {}).get("data") or {}
        if n == "ResourceSendRequest":
            reqs[a["requestId"]] = {"url": a.get("url", ""), "method": a.get("requestMethod"), "send": e["ts"] / 1000}
        elif n == "ResourceReceiveResponse" and a.get("requestId") in reqs:
            r = reqs[a["requestId"]]
            t = a.get("timing") or {}
            r["ttfb_abs"] = (t["requestTime"] * 1000 + t["receiveHeadersEnd"]) if t else e["ts"] / 1000
            r["status"] = a.get("statusCode")
        elif n == "ResourceFinish" and a.get("requestId") in reqs:
            r = reqs[a["requestId"]]
            r["finish"] = a.get("finishTime", 0) * 1000 or e["ts"] / 1000
            r["bytes"] = a.get("encodedDataLength")

    data = [r for r in reqs.values() if ("/api/" in r["url"] or r["method"] == "POST") and "finish" in r]
    if not data:
        print("no data requests in trace")
        return
    t0 = min(r["send"] for r in data)

    long_tasks = []
    for e in events:
        if (e.get("pid"), e.get("tid")) == main_thread and e.get("ph") == "X" and e.get("name") == "RunTask" and e.get("dur", 0) > 50_000:
            start, end = e["ts"], e["ts"] + e["dur"]
            inner = collections.Counter()
            for c in events:
                if (c.get("pid"), c.get("tid")) == main_thread and c.get("ph") == "X" and start <= c["ts"] < end and c is not e:
                    if c.get("name") in ("FunctionCall", "EvaluateScript", "v8.compile", "ParseHTML", "Layout", "UpdateLayoutTree",
                                         "Paint", "MajorGC", "MinorGC", "V8.GC_SCAVENGER", "BlinkGC.AtomicPhase", "v8.run",
                                         "TimerFire", "FireAnimationFrame", "EventDispatch", "RunMicrotasks", "ParseAuthorStyleSheet"):
                        inner[c["name"]] += c.get("dur", 0)
            long_tasks.append((start / 1000 - t0, e["dur"] / 1000, inner.most_common(3)))

    lines = [f"# Trace breakdown — `{pathlib.Path(src).name}`\n",
             "Times in ms from the first data request. TTFB = request sent → first response byte "
             "(for Server Actions this is the Next.js server + the .NET API behind it).\n",
             "| request | sent | TTFB | download | done | bytes |", "|---|---:|---:|---:|---:|---:|"]
    for r in sorted(data, key=lambda r: r["send"]):
        ttfb = r.get("ttfb_abs", r["finish"]) - r["send"]
        dl = r["finish"] - r.get("ttfb_abs", r["finish"])
        label = r["url"].split("?")[0].replace("http://localhost:3000", "")
        lines.append(f"| `{r['method']} {label[:70]}` | {r['send'] - t0:,.0f} | {ttfb:,.0f} | {dl:,.0f} | {r['finish'] - t0:,.0f} | {r.get('bytes') or 0:,} |")
    lines += ["\n## Main-thread long tasks (> 50 ms)\n", "| start | duration | top activities (ms) |", "|---:|---:|---|"]
    for start, dur, inner in long_tasks:
        lines.append(f"| {start:,.0f} | {dur:,.0f} | " + ", ".join(f"{n} {d / 1000:,.0f}" for n, d in inner) + " |")
    lines.append(f"\nLong tasks total: {sum(d for _, d, _ in long_tasks):,.0f} ms")
    text = "\n".join(lines)
    if out:
        pathlib.Path(out).write_text(text, encoding="utf-8")
    print(text)


if __name__ == "__main__":
    main(*sys.argv[1:3])
