"""One table of the key journey metrics across several journeys.mjs labels (round 2), with run ranges, so sets can be
compared side by side: median / p95 [min–max] per step, LCP and INP, plus J5's click → painted marks.

Usage: python journey_table.py <journeys dir> <label> [<label> ...] > table.md
"""
import collections
import json
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).parent))
from stats import summary  # noqa: E402


def cell(vals):
    s = summary(vals)
    if not s.get("n"):
        return "–"
    return f"{s['median']:,} / {s['p95']:,} [{s['min']:,}–{s['max']:,}]"


def load(folder):
    rows = collections.defaultdict(lambda: collections.defaultdict(list))
    errors = collections.Counter()
    for p in sorted(folder.glob("J*-*.json")):
        r = json.loads(p.read_text(encoding="utf-8"))
        if r["warmup"]:
            continue
        key = (r["journey"], r["role"])
        if r["error"]:
            errors[key] += 1
        # steps completed before an error are still valid measurements of those steps
        for s in r["steps"]:
            rows[key][s["name"]].append(s["ms"])
        if r["error"]:
            continue
        lv = r.get("vitalsAfterLoad") or r.get("vitals") or {}
        rows[key]["LCP"].append(lv.get("lcp"))
        rows[key]["INP"].append((r.get("vitals") or {}).get("inp"))
        for m in r.get("marks") or []:
            rows[key][f"painted: {m['kind']} {m['size']}"].append(m["ms"])
    return rows, errors


def main(base, labels):
    base = pathlib.Path(base)
    data = {l: load(base / l) for l in labels}
    keys = sorted({k for rows, _ in data.values() for k in rows})
    print("| journey | role | metric | " + " | ".join(labels) + " |")
    print("|---|---|---|" + "---|" * len(labels))
    for key in keys:
        metrics = []
        for rows, _ in data.values():
            for m in rows.get(key, {}):
                if m not in metrics:
                    metrics.append(m)
        metrics = [m for m in metrics if not m.startswith(("read-", "close-"))] + \
                  sorted(m for m in metrics if m.startswith(("read-", "close-")))
        for m in metrics:
            if m.startswith("close-"):
                continue
            print(f"| {key[0]} | {key[1]} | {m} | " + " | ".join(cell(data[l][0].get(key, {}).get(m, [])) for l in labels) + " |")
        errs = [str(data[l][1].get(key, 0)) for l in labels]
        if any(e != "0" for e in errs):
            print(f"| {key[0]} | {key[1]} | failed runs | " + " | ".join(errs) + " |")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2:])
