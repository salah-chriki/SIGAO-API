"""Split on-CPU managed time of a dotnet-trace profile into request phases.

Each CPU_TIME stack is assigned to the first matching phase, checked in this order (so a mapper that
triggers lazy EF work counts as mapping, JSON writing that calls into GC counts as serialisation):
  serialize  System.Text.Json / Kestrel response writing
  map        sigao.api.Mappers.*
  query      EF Core query pipeline + SqlClient (execute, read, materialise, change tracking, fix-up)
  gc         GC / finalizer threads
  other      everything else (ASP.NET Core pipeline, auth, thread-pool plumbing)

Usage: python phase_split.py <trace.speedscope.json[.gz]> [out.md]
"""
import collections
import gzip
import json
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).parent))
from flame_summary import ON_CPU, stacks  # noqa: E402

PHASES = [
    ("serialize", ("System.Text.Json", "Kestrel.Core.Internal.Http.HttpResponsePipeWriter", "ConcurrentPipeWriter")),
    ("map", ("sigao.api.Mappers",)),
    ("query", ("Microsoft.EntityFrameworkCore", "Microsoft.Data.SqlClient")),
    ("gc", ("GC.RunFinalizers", "PollGC", "System.GC", "GCHeap")),
]


def main(src, out=None):
    opener = gzip.open if src.endswith(".gz") else open
    with opener(src, "rt", encoding="utf-8") as f:
        d = json.load(f)
    frames = [f["name"] for f in d["shared"]["frames"]]
    phase = collections.Counter()
    total = 0
    for prof in d["profiles"]:
        for st, w in stacks(prof):
            if len(st) < 2 or frames[st[-1]] != ON_CPU:
                continue
            names = [frames[i] for i in st[:-1]]
            total += w
            for label, keys in PHASES:
                if any(k in n for n in names for k in keys):
                    phase[label] += w
                    break
            else:
                phase["other"] += w
    lines = [f"# Phase split — `{pathlib.Path(src).name}`\n", f"{total / 1000:,.1f} s on-CPU managed time.\n",
             "| phase | s | % |", "|---|---:|---:|"]
    for k in ("query", "map", "serialize", "gc", "other"):
        lines.append(f"| {k} | {phase[k] / 1000:,.2f} | {100 * phase[k] / max(total, 1):.1f} |")
    text = "\n".join(lines)
    if out:
        pathlib.Path(out).write_text(text, encoding="utf-8")
    print(text)


if __name__ == "__main__":
    main(*sys.argv[1:3])
