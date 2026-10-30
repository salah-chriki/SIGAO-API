"""Response-equivalence harness for local fixes: snapshot every journey endpoint for a set of users,
then diff two snapshots.

Canonical form = parsed JSON re-serialised with sorted object keys (key order and whitespace are not
semantic; array order IS compared). Fields that change on every login or every DB rebuild are blanked,
see VOLATILE. Run against a freshly rebuilt SIGAO_DB_PERF (datagen/run.sh) so data is identical.

Usage:
  PERF_PASSWORD=... python api_snapshot.py take <dir>
  python api_snapshot.py diff <dir-a> <dir-b>
  python api_snapshot.py check <dir> perf/contract/reference-index.json   # contract test vs the pre-migration API
"""
import gzip
import hashlib
import json
import os
import pathlib
import subprocess
import sys
import urllib.request

API = os.environ.get("API_URL", "http://localhost:5010/api")
SQL_SERVER = os.environ.get("SQL_SERVER", ".\\SQLEXPRESS01")
DB = os.environ.get("PERF_DB", "SIGAO_DB_PERF")
USERS = ["admin@onssa.gov.ma", "perf.sm.0017@sigao.test", "perf.sm.0001@sigao.test", "perf.st.0064@sigao.test",
         "perf.ce.0008@sigao.test", "perf.sb.0022@sigao.test", "perf.sor.0020@sigao.test", "perf.tp.0020@sigao.test"]
ENDPOINTS = ["projects", "projects/summary", "projects/kpis", "projects/recent-history", "projects/recent-history?limit=20",
             "notifications/my-notifications", "projectMasters", "users", "directions", "divisions", "auth/validate"]
# Per user, endpoints keyed by one of their projects
PER_PROJECT = ["projects/{id}", "projects/{id}/details", "projects/{id}/dao-detail", "documents/dao/{id}"]
# Change on every login / rebuild (login stamps; generator stamps PasswordLastChangedAt at run time)
VOLATILE = {"lastLoginAt", "passwordLastChangedAt", "failedLoginAttempts", "lockedUntil"}


def canon(x):
    if isinstance(x, dict):
        return {k: (None if k in VOLATILE else canon(v)) for k, v in sorted(x.items())}
    if isinstance(x, list):
        return [canon(v) for v in x]
    return x


def http(method, url, token=None, body=None):
    req = urllib.request.Request(url, method=method, data=json.dumps(body).encode() if body else None,
                                 headers={"Content-Type": "application/json", **({"Authorization": f"Bearer {token}"} if token else {})})
    try:
        with urllib.request.urlopen(req, timeout=300) as r:
            return r.status, r.read()
    except urllib.error.HTTPError as e:
        return e.code, e.read()


def projects_of(email, n=2):
    q = (f"SET NOCOUNT ON; SELECT TOP {n} p.Id FROM Projects p JOIN Users u ON u.Email='{email}' "
         "WHERE p.InitiatorId=u.Id OR u.Role='Admin' OR EXISTS (SELECT 1 FROM UserProjectAccess a WHERE a.UserId=u.Id "
         "AND a.DirectionId=p.DirectionId AND (a.DivisionId IS NULL OR a.DivisionId=p.DivisionId)) ORDER BY p.Id")
    out = subprocess.run(["sqlcmd", "-S", SQL_SERVER, "-E", "-C", "-d", DB, "-h", "-1", "-W", "-Q", q],
                         capture_output=True, text=True, check=True).stdout
    return [line.strip() for line in out.splitlines() if line.strip()]


def take(folder):
    folder = pathlib.Path(folder)
    folder.mkdir(parents=True, exist_ok=True)
    index = {}
    for email in USERS:
        status, body = http("POST", f"{API}/auth/login", body={"email": email, "password": os.environ["PERF_PASSWORD"]})
        token = json.loads(body)["token"]
        eps = ENDPOINTS + [p.format(id=pid) for pid in projects_of(email) for p in PER_PROJECT]
        for ep in eps:
            status, body = http("GET", f"{API}/{ep}", token)
            try:
                data = canon(json.loads(body)) if body else None
            except ValueError:
                data = {"<non-json>": body.decode("utf-8", "replace")[:2000]}
            text = json.dumps({"status": status, "body": data}, ensure_ascii=False, separators=(",", ":"))
            key = f"{email} GET /{ep}"
            name = hashlib.sha1(key.encode()).hexdigest()[:16]
            with gzip.open(folder / f"{name}.json.gz", "wt", encoding="utf-8") as f:
                f.write(text)
            index[key] = {"file": f"{name}.json.gz", "status": status, "sha256": hashlib.sha256(text.encode()).hexdigest(),
                          "bytes_raw": len(body)}
            print(f"{status} {len(body):>12,} B  {key}")
    (folder / "index.json").write_text(json.dumps(index, indent=1), encoding="utf-8")


def first_diff(a, b, path="$"):
    if type(a) is not type(b):
        return f"{path}: type {type(a).__name__} vs {type(b).__name__}"
    if isinstance(a, dict):
        for k in sorted(set(a) | set(b)):
            if k not in a or k not in b:
                return f"{path}.{k}: present only in {'B' if k not in a else 'A'}"
            d = first_diff(a[k], b[k], f"{path}.{k}")
            if d:
                return d
        return None
    if isinstance(a, list):
        if len(a) != len(b):
            return f"{path}: length {len(a)} vs {len(b)}"
        for i, (x, y) in enumerate(zip(a, b)):
            d = first_diff(x, y, f"{path}[{i}]")
            if d:
                return d
        return None
    return None if a == b else f"{path}: {str(a)[:80]!r} vs {str(b)[:80]!r}"


def diff(a, b):
    ia = json.loads((pathlib.Path(a) / "index.json").read_text(encoding="utf-8"))
    ib = json.loads((pathlib.Path(b) / "index.json").read_text(encoding="utf-8"))
    same = differ = 0
    for key in sorted(set(ia) | set(ib)):
        if key not in ia or key not in ib:
            print(f"MISSING in {'A' if key not in ia else 'B'}: {key}")
            differ += 1
            continue
        if ia[key]["sha256"] == ib[key]["sha256"]:
            same += 1
            continue
        differ += 1
        load = lambda d, k: json.loads(gzip.open(pathlib.Path(d) / k["file"], "rt", encoding="utf-8").read())
        print(f"DIFF {key}: {first_diff(load(a, ia[key]), load(b, ib[key]))}")
    print(f"{same} identical, {differ} different")
    return differ == 0


def check(folder, reference):
    """Contract check: every response in a fresh snapshot must hash to the committed reference
    (perf/contract/reference-index.json), i.e. be identical in content to the pre-migration API."""
    ref = json.loads(pathlib.Path(reference).read_text(encoding="utf-8"))
    got = json.loads((pathlib.Path(folder) / "index.json").read_text(encoding="utf-8"))
    bad = [k for k in ref if k not in got or got[k]["sha256"] != ref[k]["sha256"] or got[k]["status"] != ref[k]["status"]]
    for k in bad:
        print(f"CONTRACT BROKEN: {k}")
    print(f"{len(ref) - len(bad)}/{len(ref)} responses match the reference")
    return not bad


if __name__ == "__main__":
    cmd = sys.argv[1]
    if cmd == "take":
        take(sys.argv[2])
    elif cmd == "diff":
        sys.exit(0 if diff(sys.argv[2], sys.argv[3]) else 1)
    elif cmd == "check":
        sys.exit(0 if check(sys.argv[2], sys.argv[3]) else 1)
