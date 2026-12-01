"""Rank hot methods from a dotnet-trace thread-time profile (dotnet-sampled-thread-time) exported to Speedscope.

dotnet-trace ends every stack with a pseudo-frame: CPU_TIME (the thread was running managed code) or
UNMANAGED_CODE_TIME (native code or blocked). Only CPU_TIME stacks are counted, attributed to the
frame beneath the pseudo-frame, so percentages are shares of on-CPU managed time.
Inclusive % = share of on-CPU time whose stack contains the frame; exclusive % = share where it is
the innermost real frame. Also groups by "area" (EF Core, System.Text.Json, ASP.NET Core, app code, ...).

Usage: python flame_summary.py <trace.speedscope.json> <out.md>
"""
import collections
import gzip
import json
import pathlib
import sys

ON_CPU = "CPU_TIME"
AREAS = [("System.Text.Json", "System.Text.Json"), ("Microsoft.EntityFrameworkCore", "EF Core"),
         ("Microsoft.Data.SqlClient", "SqlClient"), ("Microsoft.AspNetCore", "ASP.NET Core"),
         ("System.Linq", "LINQ"), ("System.Runtime.CompilerServices.AsyncTaskMethodBuilder", "async machinery"),
         ("Serilog", "Serilog"), ("sigao", "app code"), ("SIGAO", "app code"), ("System.Collections", "collections"),
         ("System.String", "strings"), ("System.Text", "text/encoding"), ("System.Net", "networking"), ("GC", "GC")]


def area(name):
    for prefix, label in AREAS:
        if prefix in name:
            return label
    return "other"


def stacks(prof):
    """Yield (stack, weight) from a 'sampled' profile, or time-weighted stacks from an 'evented' one
    (dotnet-trace's Speedscope export: O/C frame events; weight = ms spent with that exact stack)."""
    if prof.get("type") == "sampled":
        yield from zip(prof["samples"], prof.get("weights") or [1] * len(prof["samples"]))
        return
    stack, last = [], prof.get("startValue", 0)
    for ev in prof.get("events", []):
        if stack and ev["at"] > last:
            yield list(stack), ev["at"] - last
        last = ev["at"]
        if ev["type"] == "O":
            stack.append(ev["frame"])
        elif stack:
            stack.pop()


def main(src, out):
    opener = gzip.open if str(src).endswith(".gz") else open
    with opener(src, "rt", encoding="utf-8") as f:
        d = json.load(f)
    frames = [f["name"] for f in d["shared"]["frames"]]
    # dotnet-trace ≥ 10 no longer ends on-CPU stacks with a CPU_TIME pseudo-frame: there, a stack is on-CPU managed
    # time when its innermost frame isn't UNMANAGED_CODE_TIME. The root pseudo-frames ("Process64 <cmd line>",
    # "Thread (id)") are dropped: they match no method, and the command line can carry secrets (--Jwt:SecretKey).
    has_cpu_marker = ON_CPU in frames
    pseudo = {i for i, n in enumerate(frames) if n.startswith(("Process", "Thread ("))}
    incl, excl, areas = collections.Counter(), collections.Counter(), collections.Counter()
    total = 0
    for prof in d["profiles"]:
        for stack, w in stacks(prof):
            stack = [i for i in stack if i not in pseudo]
            if not stack:
                continue
            if has_cpu_marker:
                if len(stack) < 2 or frames[stack[-1]] != ON_CPU:
                    continue
                stack = stack[:-1]
            elif frames[stack[-1]] == "UNMANAGED_CODE_TIME":
                continue
            leaf = frames[stack[-1]]
            total += w
            excl[leaf] += w
            seen = set()
            for i in stack:
                n = frames[i]
                if n not in seen:
                    incl[n] += w
                    seen.add(n)
            # area = innermost non-"other" frame on the stack
            for i in reversed(stack):
                a = area(frames[i])
                if a != "other":
                    areas[a] += w
                    break
            else:
                areas["other"] += w
    lines = [f"# CPU profile — `{pathlib.Path(src).name}`\n", f"{total / 1000:,.1f} s of on-CPU managed thread time across all threads "
             f"({'CPU_TIME stacks' if has_cpu_marker else 'stacks not ending in UNMANAGED_CODE_TIME (dotnet-trace ≥ 10)'}). "
             "Sampled thread time (~100 Hz): an estimate, not exact CPU accounting.\n",
             "## By area (innermost recognised frame)\n", "| % | area |", "|---:|---|"]
    lines += [f"| {100 * v / total:.1f} | {k} |" for k, v in areas.most_common()]
    lines += ["\n## Hottest methods — exclusive (self time)\n", "| % | method |", "|---:|---|"]
    lines += [f"| {100 * v / total:.1f} | `{k[:160]}` |" for k, v in excl.most_common(25)]
    lines += ["\n## Hottest app/framework methods — inclusive\n", "| % | method |", "|---:|---|"]
    interesting = [(k, v) for k, v in incl.most_common(400) if any(s in k for s in ("sigao", "SIGAO", "Controller", "Repository", "Service", "Mapper", "JsonSerializer", "SaveChanges", "ToListAsync", "Middleware"))]
    lines += [f"| {100 * v / total:.1f} | `{k[:160]}` |" for k, v in interesting[:40]]
    pathlib.Path(out).write_text("\n".join(lines), encoding="utf-8")
    print(out)


if __name__ == "__main__":
    main(*sys.argv[1:3])
