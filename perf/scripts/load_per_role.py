"""Per-role latency across several seeded 50-VU bench runs (round 2): for each role, p95 over all its calls in each run
(and the run range), then p95 per role × endpoint as [min–max over runs], against the 300 ms per-endpoint budget.

Usage: python load_per_role.py <run-dir> [<run-dir> ...] > PER-ROLE.md   (bench runs: STEPS=50, one step)
"""
import collections
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).parent))
from summarize_k6 import load_k6  # noqa: E402
from stats import pct  # noqa: E402

BUDGET = 300
PLATEAU_SKIP_S = 15  # same as summarize_k6: the first 15 s of a step is ramp


def plateau(run_dir):
    rows, first = load_k6(pathlib.Path(run_dir) / "k6.csv.gz")
    step = max(rows)
    start = min(r[0] for r in rows[step])
    return [r for r in rows[step] if r[0] >= start + PLATEAU_SKIP_S]


def main(dirs):
    runs = {pathlib.Path(d).name: plateau(d) for d in dirs}
    roles = sorted({r[4] for rs in runs.values() for r in rs})
    names = sorted({r[1] for rs in runs.values() for r in rs})
    print(f"# Per-role latency at 50 VUs — {', '.join(runs)}\n")
    print("Seeded runs, each on a fresh database and API (`env/run-load.sh bench`). Plateau only. "
          "VU mix per 50: ST 25, SM 6, CE 6, SB 4, SOR 4, TP 4, Admin 1 (`load/k6-stepped.js`).\n")
    print("## All calls per role: p95 ms per run (median ms, requests, failed)\n")
    print("| role | " + " | ".join(runs) + " | p95 range |")
    print("|---|" + "---|" * len(runs) + "---|")
    for role in roles:
        cells, p95s = [], []
        for rs in runs.values():
            v = [r[2] for r in rs if r[4] == role]
            p95s.append(pct(v, 95))
            cells.append(f"**{pct(v, 95):,.0f}** ({pct(v, 50):,.0f}, {len(v):,}, {sum(r[3] for r in rs if r[4] == role)})")
        print(f"| {role} | " + " | ".join(cells) + f" | {min(p95s):,.0f}–{max(p95s):,.0f} |")
    print(f"\n## p95 ms per role × endpoint, [min–max over the {len(runs)} runs] (budget {BUDGET}; ⚠ ≥ half of it)\n")
    print("| endpoint | " + " | ".join(roles) + " |")
    print("|---|" + "---:|" * len(roles))
    worst = []
    for n in names:
        cells = []
        for role in roles:
            per_run = [pct([r[2] for r in rs if r[1] == n and r[4] == role], 95) for rs in runs.values()]
            per_run = [p for p in per_run if p is not None]
            if not per_run:
                cells.append("–")
                continue
            lo, hi = min(per_run), max(per_run)
            worst.append((hi, role, n))
            flag = " ❌" if hi > BUDGET else (" ⚠" if hi >= BUDGET / 2 else "")
            cells.append(f"{lo:,.0f}–{hi:,.0f}{flag}")
        print(f"| {n} | " + " | ".join(cells) + " |")
    print("\n## Highest per-role endpoint p95 (worst run)\n")
    for hi, role, n in sorted(worst, reverse=True)[:8]:
        print(f"- {role} `{n}`: {hi:,.0f} ms")


if __name__ == "__main__":
    main(sys.argv[1:])
