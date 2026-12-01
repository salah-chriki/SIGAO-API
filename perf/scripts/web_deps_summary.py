"""Summarise a dependency-cruiser JSON graph of SIGAO-3/src into markdown.

Reports: folder-level dependency matrix (layers), import cycles, fan-in / fan-out hotspots,
and which modules import heavy third-party packages (and whether statically).

Usage: python web_deps_summary.py <web-deps.json> <out.md>
"""
import collections
import json
import sys

HEAVY = ("recharts", "exceljs", "json-2-csv", "react-day-picker", "embla-carousel-react", "date-fns-tz", "zod")


def layer(path):
    parts = path.replace("\\", "/").split("/")
    if parts[0] != "src":
        return parts[0]
    if parts[1] == "app":
        return "app/" + parts[2] if len(parts) > 3 else "app"
    if parts[1] == "components":
        return "components/" + parts[2] if len(parts) > 3 else "components"
    return parts[1]


def main(src, out):
    d = json.load(open(src, encoding="utf-8"))
    mods = [m for m in d["modules"] if m["source"].startswith("src/")]
    fan_in = collections.Counter()
    fan_out = {}
    matrix = collections.Counter()
    heavy = collections.defaultdict(list)
    cycles = set()
    for m in mods:
        local = [x for x in m["dependencies"] if x["resolved"].startswith("src/")]
        fan_out[m["source"]] = len(local)
        for x in local:
            fan_in[x["resolved"]] += 1
            a, b = layer(m["source"]), layer(x["resolved"])
            if a != b:
                matrix[(a, b)] += 1
            if x.get("circular"):
                cyc = tuple(c["name"] if isinstance(c, dict) else c for c in x.get("cycle", []))
                if cyc:
                    i = cyc.index(min(cyc))
                    cycles.add(cyc[i:] + cyc[:i])
        for x in m["dependencies"]:
            name = x["module"]
            if name.startswith(HEAVY):
                heavy[name.split("/")[0]].append((m["source"], "dynamic" if x.get("dynamic") else "static"))

    with open(out, "w", encoding="utf-8") as f:
        f.write("# Frontend module dependency graph (SIGAO-3/src)\n\n")
        f.write(f"{len(mods)} modules, {sum(fan_out.values())} local import edges. Source: `web-deps.json` (dependency-cruiser 16.10.4).\n\n")
        f.write("## Cross-folder edges (from → to : imports)\n\n| from | to | n |\n|---|---|---:|\n")
        for (a, b), n in sorted(matrix.items(), key=lambda kv: -kv[1]):
            f.write(f"| {a} | {b} | {n} |\n")
        f.write(f"\n## Import cycles ({len(cycles)})\n\n")
        for c in sorted(cycles, key=len):
            f.write("- " + " → ".join(f"`{p}`" for p in c) + "\n")
        f.write("\n## Fan-in (most imported local modules)\n\n| imported by | module |\n|---:|---|\n")
        for p, n in fan_in.most_common(20):
            f.write(f"| {n} | `{p}` |\n")
        f.write("\n## Fan-out (modules importing the most local modules)\n\n| imports | module |\n|---:|---|\n")
        for p, n in sorted(fan_out.items(), key=lambda kv: -kv[1])[:15]:
            f.write(f"| {n} | `{p}` |\n")
        f.write("\n## Heavy third-party packages: who imports them\n\n")
        for pkg in sorted(heavy):
            f.write(f"- **{pkg}**: " + ", ".join(f"`{s}` ({k})" for s, k in sorted(set(heavy[pkg]))) + "\n")


if __name__ == "__main__":
    main(*sys.argv[1:3])
