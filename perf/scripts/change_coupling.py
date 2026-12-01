"""Change coupling from git history (code-maat style "coupling" + "revisions" analyses).

For every pair of files changed in the same commit, counts shared commits and reports
degree = shared / average(revisions of each file). Merge commits and bulk commits
(> MAX_FILES files, typically formatting or scaffolding) are skipped as noise.

Usage: python change_coupling.py <repo> <out.md> [--since 2025-01-01]
"""
import argparse
import collections
import itertools
import subprocess
import sys

MAX_FILES = 30
MIN_SHARED = 4
MIN_DEGREE = 0.5
IGNORED_SUFFIXES = (".lock", "package-lock.json", ".Designer.cs", "ModelSnapshot.cs", ".lscache", ".png", ".ico", ".pdf", ".xlsx")


def commits(repo, since):
    cmd = ["git", "-C", repo, "log", "--no-merges", "--name-only", "--format=@@%h", f"--since={since}"]
    out = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", check=True).stdout
    current = None
    files = []
    for line in out.splitlines():
        if line.startswith("@@"):
            if current is not None:
                yield current, files
            current, files = line[2:], []
        elif line.strip() and not line.endswith(IGNORED_SUFFIXES):
            files.append(line.strip())
    if current is not None:
        yield current, files


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("repo")
    ap.add_argument("out")
    ap.add_argument("--since", default="2000-01-01")
    args = ap.parse_args()

    revisions = collections.Counter()
    shared = collections.Counter()
    n_commits = skipped = 0
    for _, files in commits(args.repo, args.since):
        files = sorted(set(files))
        if not files:
            continue
        if len(files) > MAX_FILES:
            skipped += 1
            continue
        n_commits += 1
        revisions.update(files)
        shared.update(itertools.combinations(files, 2))

    rows = []
    for (a, b), n in shared.items():
        if n < MIN_SHARED:
            continue
        degree = n / ((revisions[a] + revisions[b]) / 2)
        if degree >= MIN_DEGREE:
            rows.append((degree, n, a, b))
    rows.sort(key=lambda r: (-r[0], -r[1]))

    with open(args.out, "w", encoding="utf-8") as f:
        f.write(f"# Change coupling — `{args.repo}`\n\n")
        f.write(f"{n_commits} commits analysed (non-merge, since {args.since}); {skipped} bulk commits (> {MAX_FILES} files) skipped.\n")
        f.write(f"Pairs shown: shared commits ≥ {MIN_SHARED} and degree ≥ {MIN_DEGREE:.0%}.\n\n")
        f.write("## Hotspots (most-revised files)\n\n| revisions | file |\n|---:|---|\n")
        for path, n in revisions.most_common(25):
            f.write(f"| {n} | `{path}` |\n")
        f.write("\n## Coupled pairs\n\n| degree | shared | file A | file B |\n|---:|---:|---|---|\n")
        for degree, n, a, b in rows[:80]:
            f.write(f"| {degree:.0%} | {n} | `{a}` | `{b}` |\n")
    print(f"{args.out}: {n_commits} commits, {len(rows)} coupled pairs", file=sys.stderr)


if __name__ == "__main__":
    main()
