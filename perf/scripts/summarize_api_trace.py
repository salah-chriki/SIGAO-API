"""Correlate the API's Serilog compact-JSON log (sigao-api-trace launch config) into a per-endpoint
trace: server time, SQL commands per request, SQL time, and which queries run back-to-back.

Request lines come from Microsoft.AspNetCore.Hosting.Diagnostics ("Request finished ..."),
SQL lines from Microsoft.EntityFrameworkCore.Database.Command ("Executed DbCommand (N ms) ...").
Both carry the RequestId scope property, which is the join key.

Usage: python summarize_api_trace.py <api-trace-*.jsonl> <out.md> [--since ISO8601] [--until ISO8601]
"""
import argparse
import collections
import datetime as dt
import json
import pathlib
import re
import sys

sys.path.insert(0, str(pathlib.Path(__file__).parent))
from stats import fmt, summary  # noqa: E402

GUID = re.compile(r"[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}", re.I)
PARAM = re.compile(r"@\w+")
WS = re.compile(r"\s+")


def route(path):
    return GUID.sub("{id}", path or "?")


def sql_shape(text):
    t = WS.sub(" ", text or "").strip()
    t = PARAM.sub("@p", t)
    return t[:220]


def ts(s):
    return dt.datetime.fromisoformat(s.replace("Z", "+00:00"))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("logs", nargs="+")
    ap.add_argument("--out", required=True)
    ap.add_argument("--since")
    ap.add_argument("--until")
    a = ap.parse_args()
    since = ts(a.since) if a.since else None
    until = ts(a.until) if a.until else None

    requests = {}
    sql = collections.defaultdict(list)
    for path in a.logs:
        for line in open(path, encoding="utf-8"):
            e = json.loads(line)
            t = ts(e["@t"])
            if (since and t < since) or (until and t > until):
                continue
            rid = e.get("RequestId")
            mt = e.get("@mt", "")
            if mt.startswith("Request finished") and rid:
                requests[rid] = {"t": t, "method": e.get("Method"), "route": route(e.get("Path")),
                                 "status": e.get("StatusCode"), "ms": float(e.get("ElapsedMilliseconds") or 0),
                                 "bytes": e.get("ContentLength")}
            elif mt.startswith("Executed DbCommand") and rid:
                ms = float(e.get("elapsed") or 0)
                sql[rid].append({"end": t, "start": t - dt.timedelta(milliseconds=ms), "ms": ms, "shape": sql_shape(e.get("commandText"))})

    by_route = collections.defaultdict(list)
    for rid, r in requests.items():
        cmds = sorted(sql.get(rid, []), key=lambda c: c["start"])
        overlap = sum(1 for i in range(1, len(cmds)) if cmds[i]["start"] < cmds[i - 1]["end"])
        r.update(n_sql=len(cmds), sql_ms=sum(c["ms"] for c in cmds), parallel=overlap, cmds=cmds)
        by_route[(r["method"], r["route"])].append(r)

    out = ["# API trace — per endpoint\n",
           f"{len(requests)} requests, {sum(len(v) for v in sql.values())} SQL commands. "
           "Server ms = Kestrel request elapsed. SQL commands within a request ran sequentially unless counted as parallel.\n",
           "| endpoint | n | server ms median / p95 | SQL cmds / req (median) | SQL ms / req (median) | parallel SQL | response bytes (median) |",
           "|---|---:|---|---:|---:|---:|---:|"]
    for (m, rt), rs in sorted(by_route.items(), key=lambda kv: -sum(r["ms"] for r in kv[1])):
        s = summary([round(r["ms"]) for r in rs])
        b = summary([r["bytes"] for r in rs if r["bytes"] is not None])
        out.append(f"| `{m} {rt}` | {len(rs)} | {s['median']:,} / {s['p95']:,} | {summary([r['n_sql'] for r in rs])['median']} "
                   f"| {round(summary([r['sql_ms'] for r in rs])['median'])} | {sum(r['parallel'] for r in rs)} "
                   f"| {b.get('median', '–') if b['n'] else '–'} |")

    out.append("\n## SQL statements by total time\n")
    shapes = collections.defaultdict(list)
    for rid, cmds in sql.items():
        rt = requests.get(rid, {}).get("route", "?")
        for c in cmds:
            shapes[(c["shape"], rt)].append(c["ms"])
    out.append("| total ms | n | median ms | endpoint | statement (normalised, truncated) |\n|---:|---:|---:|---|---|")
    for (shape, rt), v in sorted(shapes.items(), key=lambda kv: -sum(kv[1]))[:30]:
        out.append(f"| {round(sum(v)):,} | {len(v)} | {summary([round(x) for x in v])['median']} | `{rt}` | `{shape}` |")

    out.append("\n## Repeated statements within one request (N+1 candidates)\n")
    for rid, cmds in sql.items():
        c = collections.Counter(x["shape"] for x in cmds)
        for shape, n in c.items():
            if n >= 5:
                out.append(f"- `{requests.get(rid, {}).get('route', '?')}`: {n}× `{shape[:140]}`")
    pathlib.Path(a.out).write_text("\n".join(dict.fromkeys(out)), encoding="utf-8")
    print(a.out)


if __name__ == "__main__":
    main()
