"""Per-step results of k6-stepped.js: latency (median/p95/p99), throughput, errors, per endpoint,
joined with the resource samples from monitor.sh, plus the knee.

Knee = first step where overall p95 exceeds 2× the 1-VU p95 OR throughput grows < 50 % of the
VU increase vs the previous step (requests/s stops scaling with load).

Usage: python summarize_k6.py <run-dir containing k6.csv.gz, os.csv, dotnet.csv, sqlwaits.tsv>
"""
import collections
import csv
import datetime as dt
import gzip
import io
import os
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).parent))
from stats import pct  # noqa: E402

STEPS = [int(s) for s in os.environ.get("STEPS", "1,5,10,20,35,50,75,100").split(",")]  # same env var as k6-stepped.js
PLATEAU_SKIP_S = 15  # ignore each step's ramp


def load_k6(path):
    rows = collections.defaultdict(list)  # step -> [(ts, name, ms, failed)]
    first = None
    with gzip.open(path, "rt", encoding="utf-8") as f:
        for r in csv.DictReader(f):
            if r["metric_name"] != "http_req_duration":
                continue
            tags = dict(kv.split("=", 1) for kv in r.get("extra_tags", "").split("&") if "=" in kv)  # custom tags: role, step
            if "step" not in tags:
                continue  # setup logins
            ts = int(r["timestamp"])
            first = ts if first is None else min(first, ts)
            rows[int(tags["step"])].append((ts, r["name"], float(r["metric_value"]), r.get("expected_response") == "false",
                                            tags.get("role", "?")))
    return rows, first


def load_os(path):
    if not path.exists():
        return []
    with open(path, encoding="utf-8-sig") as f:
        rd = csv.reader(f)
        head = next(rd)
        out = []
        for r in rd:
            try:
                # typeperf writes UTC here (header says "Coordinated Universal Time"), like k6's epoch seconds
                t = dt.datetime.strptime(r[0], "%m/%d/%Y %H:%M:%S.%f").replace(tzinfo=dt.timezone.utc).timestamp()
            except ValueError:
                continue
            vals = {}
            for h, v in zip(head[1:], r[1:]):
                key = h.split("\\", 3)[-1]  # drop the \\MACHINE\ prefix → "Process(sigao.api)\% Processor Time"
                try:
                    vals[key] = float(v)
                except ValueError:
                    pass
            out.append((t, vals))
        return out


def load_dotnet(path):
    if not path.exists():
        return []
    out = []
    with open(path, encoding="utf-8") as f:
        for r in csv.DictReader(f):
            try:
                t = dt.datetime.strptime(r["Timestamp"][:19], "%m/%d/%Y %H:%M:%S").replace(tzinfo=dt.timezone.utc).timestamp()
            except (ValueError, KeyError):
                continue
            out.append((t, r["Counter Name"], float(r["Mean/Increment"] or 0)))
    return out


def main(run_dir):
    d = pathlib.Path(run_dir)
    rows, first = load_k6(d / "k6.csv.gz")
    os_samples = load_os(d / "os.csv")
    dn = load_dotnet(d / "dotnet.csv")
    out = [f"# Stepped load test — `{d.name}`\n",
           "Per step: plateau only (first 15 s ramp excluded). Latency = k6 `http_req_duration` across all API calls.\n",
           "| VUs | req/s | median ms | p95 ms | p99 ms | errors | API CPU % (1 core = 100) | SQL CPU % | machine CPU % "
           "| thread-pool queue | GC heap MB | alloc MB/s | gen2 GCs / 5 s | GC pause % | lock contentions / s |",
           "|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|"]
    per_step = {}
    for step, rs in sorted(rows.items()):
        t0 = min(r[0] for r in rs) + PLATEAU_SKIP_S
        plateau = [r for r in rs if r[0] >= t0]
        if not plateau:
            continue
        t1 = max(r[0] for r in plateau)
        dur = max(1, t1 - t0)
        lat = [r[2] for r in plateau]
        errs = sum(r[3] for r in plateau)

        def mean_os(key):
            v = [val for s in os_samples if t0 <= s[0] <= t1 for k, val in s[1].items() if key in k]
            return round(sum(v) / len(v)) if v else "–"

        def mean_dn(name_part, scale=1.0):
            # counters split by dimension (e.g. per GC generation) are summed per sample, then averaged
            per_ts = collections.defaultdict(float)
            for x in dn:
                if t0 <= x[0] <= t1 and x[1].startswith(name_part):
                    per_ts[x[0]] += x[2]
            return round(sum(per_ts.values()) / len(per_ts) * scale, 1) if per_ts else "–"

        rps = len(plateau) / dur
        per_step[step] = {"rps": rps, "p95": pct(lat, 95), "plateau": plateau}
        out.append(f"| {STEPS[step]} | {rps:,.1f} | {pct(lat, 50):,.0f} | {pct(lat, 95):,.0f} | {pct(lat, 99):,.0f} | {errs} "
                   f"| {mean_os('sigao.api)\\% Processor Time')} | {mean_os('sqlservr)\\% Processor Time')} "
                   f"| {mean_os('_Total)\\% Processor Time')} | {mean_dn('dotnet.thread_pool.queue.length')} "
                   f"| {mean_dn('dotnet.gc.last_collection.heap.size', 1 / 1048576)} "
                   f"| {mean_dn('dotnet.gc.heap.total_allocated', 1 / 1048576 / 5)} "
                   f"| {mean_dn('dotnet.gc.collections ({collection} / 5 sec)[gc.heap.generation=gen2]')} "
                   f"| {mean_dn('dotnet.gc.pause.time', 100 / 5)} | {mean_dn('dotnet.monitor.lock_contentions', 1 / 5)} |")

    knee = None
    base = per_step.get(0, {}).get("p95")
    keys = sorted(per_step)
    for prev, cur in zip(keys, keys[1:]):
        vu_growth = STEPS[cur] / STEPS[prev]
        rps_growth = per_step[cur]["rps"] / per_step[prev]["rps"]
        if (base and per_step[cur]["p95"] > 2 * base) or rps_growth - 1 < 0.5 * (vu_growth - 1):
            knee = cur
            break
    out.append("")
    out.append(f"**Knee:** {'at ' + str(STEPS[knee]) + ' VUs' if knee is not None else 'not reached'} "
               f"(rule: p95 > 2× the 1-VU p95, or req/s growth < half the VU growth).\n")

    out.append("## p95 ms per endpoint per step\n")
    names = sorted({r[1] for s in per_step.values() for r in s["plateau"]})
    out.append("| endpoint | " + " | ".join(str(STEPS[k]) for k in keys) + " |")
    out.append("|---|" + "---:|" * len(keys))
    for n in names:
        cells = []
        for k in keys:
            v = [r[2] for r in per_step[k]["plateau"] if r[1] == n]
            cells.append(f"{pct(v, 95):,.0f}" if v else "–")
        out.append(f"| {n} | " + " | ".join(cells) + " |")

    # Round 2: per role (k6 tag `role`, one per VU slot; ROLE_CYCLE in k6-stepped.js sets the mix)
    roles = sorted({r[4] for s in per_step.values() for r in s["plateau"]})
    out.append("\n## Per role: median / p95 / p99 ms (requests, failed) per step\n")
    out.append("| role | " + " | ".join(str(STEPS[k]) for k in keys) + " |")
    out.append("|---|" + "---|" * len(keys))
    for role in roles:
        cells = []
        for k in keys:
            rs = [r for r in per_step[k]["plateau"] if r[4] == role]
            v = [r[2] for r in rs]
            cells.append(f"{pct(v, 50):,.0f} / {pct(v, 95):,.0f} / {pct(v, 99):,.0f} ({len(v):,}, {sum(r[3] for r in rs)})" if v else "–")
        out.append(f"| {role} | " + " | ".join(cells) + " |")
    top = keys[-1]
    out.append(f"\n## Per role × endpoint: p95 ms at {STEPS[top]} VUs (n)\n")
    out.append("| endpoint | " + " | ".join(roles) + " |")
    out.append("|---|" + "---:|" * len(roles))
    for n in names:
        cells = []
        for role in roles:
            v = [r[2] for r in per_step[top]["plateau"] if r[1] == n and r[4] == role]
            cells.append(f"{pct(v, 95):,.0f} ({len(v)})" if v else "–")
        out.append(f"| {n} | " + " | ".join(cells) + " |")
    (d / "SUMMARY.md").write_text("\n".join(out), encoding="utf-8")
    print(d / "SUMMARY.md")


if __name__ == "__main__":
    main(sys.argv[1])
