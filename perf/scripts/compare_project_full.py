"""Comparison harness for ADR 0002 step 3: GET /projects/{id}/full vs the project's element of GET /projects.

For every user, fetches the full list (the old detail page's input), then every project in it through /full, and
compares them in canonical form (api_snapshot.canon: sorted keys, array order kept, login stamps blanked). Also:
up to 25 projects outside the user's scope must answer 403, and an unknown id 404.

Usage: PERF_PASSWORD=... [API_URL=http://localhost:5011/api] python compare_project_full.py [out.md]
"""
import json
import os
import pathlib
import subprocess
import sys
import time
import urllib.error
import urllib.request

sys.path.insert(0, str(pathlib.Path(__file__).parent))
from api_snapshot import USERS, canon, first_diff  # noqa: E402

API = os.environ.get("API_URL", "http://localhost:5010/api")
SQL_SERVER = os.environ.get("SQL_SERVER", ".\\SQLEXPRESS01")
DB = os.environ.get("PERF_DB", "SIGAO_DB_PERF")


def call(path, token=None, body=None):
    req = urllib.request.Request(f"{API}/{path}", data=json.dumps(body).encode() if body else None,
                                 method="POST" if body else "GET",
                                 headers={"Content-Type": "application/json", **({"Authorization": f"Bearer {token}"} if token else {})})
    try:
        with urllib.request.urlopen(req, timeout=300) as r:
            raw = r.read()
            return r.status, json.loads(raw) if raw else None, len(raw)
    except urllib.error.HTTPError as e:
        return e.code, None, 0


def all_project_ids():
    out = subprocess.run(["sqlcmd", "-S", SQL_SERVER, "-E", "-C", "-d", DB, "-h", "-1", "-W", "-Q",
                          "SET NOCOUNT ON; SELECT Id FROM Projects ORDER BY Id"], capture_output=True, text=True, check=True).stdout
    return [line.strip() for line in out.splitlines() if line.strip()]


def main(out=None):
    every = all_project_ids()
    rows, failures = [], []
    for email in USERS:
        _, login, _ = call("auth/login", body={"email": email, "password": os.environ["PERF_PASSWORD"]})
        token = login["token"]
        t0 = time.perf_counter()
        status, items, list_bytes = call("projects", token)
        list_s = time.perf_counter() - t0
        assert status == 200, (email, status)
        same = 0
        full_bytes, full_s = [], []
        for item in items:
            t0 = time.perf_counter()
            status, one, n = call(f"projects/{item['id']}/full", token)
            full_s.append(time.perf_counter() - t0)
            full_bytes.append(n)
            d = f"status {status}" if status != 200 else first_diff(canon(item), canon(one))
            if d:
                failures.append(f"{email} {item['id']}: {d}")
            else:
                same += 1
        in_scope = {p["id"] for p in items}
        outside = [i for i in every if i not in in_scope][:25]
        forbidden = sum(call(f"projects/{i}/full", token)[0] == 403 for i in outside)
        if forbidden != len(outside):
            failures.append(f"{email}: {len(outside) - forbidden} of {len(outside)} out-of-scope ids not 403")
        missing = call("projects/00000000-0000-0000-0000-000000000000/full", token)[0]
        if missing != 404:
            failures.append(f"{email}: unknown id answered {missing}")
        full_s.sort()
        rows.append(f"| {email} | {len(items):,} | {same:,} | {list_bytes:,} | {max(full_bytes, default=0):,} | "
                    f"{list_s * 1000:,.0f} | {full_s[len(full_s) // 2] * 1000 if full_s else 0:,.0f} | {forbidden}/{len(outside)} | {missing} |")
        print(rows[-1], flush=True)

    lines = ["# ADR 0002 step 3: `/projects/{id}/full` vs `/projects`", "",
             f"API {API}. Every project in each user's list, compared in canonical form (sorted keys, array order kept).", "",
             "| user | projects in list | identical via /full | list bytes | largest /full bytes | list ms | /full median ms | out of scope → 403 | unknown id |",
             "|---|---:|---:|---:|---:|---:|---:|---:|---:|", *rows, "",
             f"**Result: {'no differences.' if not failures else f'{len(failures)} failure(s).'}**", ""]
    lines += [f"- {f}" for f in failures[:50]]
    text = "\n".join(lines) + "\n"
    if out:
        pathlib.Path(out).write_text(text, encoding="utf-8")
    print(text[text.index("**Result"):])
    sys.exit(1 if failures else 0)


if __name__ == "__main__":
    main(*sys.argv[1:2])
