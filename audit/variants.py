"""Variant enumeration for sigao-action-without-object-authorization (audit/semgrep/sigao-security.yml), for
machines without Semgrep. Lists every controller action that takes an id-like string parameter and has no scope,
ownership or role guard. Run: python -I audit/variants.py ."""
import pathlib
import re
import sys

GUARDS = re.compile(r"DenyUnlessInScopeAsync|DenyUnlessOwnAsync|InScopeAsync|ScopeUserId\(\)|AccessibleProjectIdsAsync"
                    r"|currentUserId\s*!=\s*\w+\s*&&\s*currentUserRole\s*!=\s*\"Admin\"")
ACTION = re.compile(r"((?:\s*\[[^\]]+\]\s*)+)public async [^(]+ (\w+)\(([^)]*)\)")


def body_of(text, start):
    i = text.index("{", start)
    depth = 0
    for j in range(i, len(text)):
        depth += {"{": 1, "}": -1}.get(text[j], 0)
        if depth == 0:
            return text[i:j]
    return text[i:]


root = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else ".")
for path in sorted((root / "Controllers").glob("*.cs")):
    text = path.read_text(encoding="utf-8-sig")
    class_guard = "RequireRole(" in text.split("class ", 1)[0]
    for m in ACTION.finditer(text):
        attrs, name, params = m.groups()
        ids = [p.split()[-1] for p in params.split(",") if re.search(r"\bstring\s+\w*(?:[iI]d)\b", p)]
        if not ids or class_guard or "RequireRole(" in attrs or "Authorize(Roles" in attrs:
            continue
        if GUARDS.search(body_of(text, m.end())):
            continue
        verb = re.search(r"Http(Get|Post|Put|Patch|Delete)(?:\(\"([^\"]*)\"\))?", attrs)
        line = text[: m.start(2)].count("\n") + 1
        print(f"{path.name}:{line}\t{verb.group(1).upper() if verb else '?'} {verb.group(2) or '' if verb else ''}\t{name}({', '.join(ids)})")
