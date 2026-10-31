"""Type-reference dependency graph for SIGAO-API, aggregated by folder (layer).

No ArchUnit/NetArchTest in the project, so this is a lexical approximation: each top-level type
declared in a .cs file is mapped to its folder; any other file mentioning that identifier is taken
to depend on it. Good enough to see layer violations (e.g. controllers using AppDbContext).

Usage: python api_deps_summary.py <SIGAO-API dir> <out.md>
"""
import collections
import pathlib
import re
import sys

SKIP_DIRS = {"bin", "obj", "Migrations", "perf", "Examples", "Docs", "uploads", "logs"}
DECL = re.compile(r"\b(?:class|interface|record|enum|struct)\s+([A-Z]\w+)")
IDENT = re.compile(r"\b[A-Z]\w+\b")
STRIP = re.compile(r'//[^\n]*|/\*.*?\*/|"(?:\\.|[^"\\])*"', re.S)


def folder(root, p):
    rel = p.relative_to(root).parts
    return rel[0] if len(rel) > 1 else "(root)"


def layer_edges(root):
    """(edges, detail): references per (from-folder, to-folder), and the "File.cs → Type" behind each edge."""
    root = pathlib.Path(root)
    files = [p for p in root.rglob("*.cs") if not SKIP_DIRS.intersection(p.relative_to(root).parts)]
    text = {p: STRIP.sub("", p.read_text(encoding="utf-8", errors="replace")) for p in files}
    owner = {}
    for p, t in text.items():
        for name in DECL.findall(t):
            owner.setdefault(name, p)
    edges = collections.Counter()
    detail = collections.defaultdict(set)
    for p, t in text.items():
        a = folder(root, p)
        for name in set(IDENT.findall(t)):
            q = owner.get(name)
            if q is None or q == p:
                continue
            b = folder(root, q)
            if a != b:
                edges[(a, b)] += 1
                detail[(a, b)].add(f"{p.name} → {name}")
    return files, owner, edges, detail


def main(root, out):
    files, owner, edges, detail = layer_edges(root)
    with open(out, "w", encoding="utf-8") as f:
        f.write("# Backend layer dependencies (SIGAO-API)\n\n")
        f.write(f"{len(files)} files, {len(owner)} declared types. Lexical type references aggregated by folder.\n\n")
        f.write("| from | to | references |\n|---|---|---:|\n")
        for (a, b), n in sorted(edges.items(), key=lambda kv: (kv[0][0], -kv[1])):
            f.write(f"| {a} | {b} | {n} |\n")
        f.write("\n## Edges that skip a layer\n\n")
        for key in [("Controllers", "Data"), ("Controllers", "Repositories"), ("Services", "Data"), ("Mappers", "Data"),
                    ("Repositories", "Services"), ("Repositories", "DTOs"), ("Models", "DTOs"), ("Repositories", "Mappers")]:
            if key in detail:
                f.write(f"- **{key[0]} → {key[1]}**: " + "; ".join(sorted(detail[key])) + "\n")


if __name__ == "__main__":
    main(*sys.argv[1:3])
