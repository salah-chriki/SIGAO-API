"""Round 3: unloaded latency and size of every GET the web app makes, per role, on the perf DB plus heavy.sql.

Usage: PERF_PASSWORD=... python -I probe.py [reps=7] > out.md
Env: API_URL (default http://localhost:5011/api), PERF_DB (default SIGAO_DB_PERF_R3)
Prints a markdown table: endpoint, role, status, bytes, median / min-max ms over `reps` after one warm-up.
"""
import json
import os
import statistics
import subprocess
import sys
import time
import urllib.error
import urllib.request

API = os.environ.get("API_URL", "http://localhost:5011/api")
DB = os.environ.get("PERF_DB", "SIGAO_DB_PERF_R3")
REPS = int(sys.argv[1]) if len(sys.argv) > 1 else 7
H1 = "9c7e818b-6532-42da-cf5b-ffd9a87cf1dc"   # heavy.sql: 404 documents, 3,003 history rows

USERS = {
    "Admin": "admin@onssa.gov.ma",
    "SM*": "perf.sm.0017@sigao.test",          # 27k notifications (heavy.sql)
    "ST": "perf.st.0064@sigao.test",
    "CE": "perf.ce.0008@sigao.test",
    "SB": "perf.sb.0022@sigao.test",
}

# What the pages call (src/lib/data.ts, session-bootstrap.ts, stores, dao-documents-v2, alerts)
COMMON = [
    "auth/validate", "auth/password-status", "directions", "divisions", "users", "projectMasters",
    "notifications/my-notifications", "alerts", "projects/kpis", "projects/dashboard-projects",
    "projects/pending-action-projects", "projects/recent-history", "projects/summary?page=1&pageSize=25",
    "projects/summary/facets",
]
PER_PROJECT = ["projects/{id}/full", "documents/dao/{id}", "documents/dao/{id}/consultations?mine=current",
               "alerts?projectId={id}"]


def http(method, url, token=None, body=None):
    req = urllib.request.Request(url, method=method, data=json.dumps(body).encode() if body else None,
                                 headers={"Content-Type": "application/json",
                                          **({"Authorization": f"Bearer {token}"} if token else {})})
    try:
        with urllib.request.urlopen(req, timeout=300) as r:
            return r.status, r.read()
    except urllib.error.HTTPError as e:
        return e.code, e.read()


def a_project(email):
    q = (f"SET NOCOUNT ON; SELECT TOP 1 p.Id FROM Projects p JOIN Users u ON u.Email='{email}' "
         "WHERE p.InitiatorId=u.Id OR EXISTS (SELECT 1 FROM UserProjectAccess a WHERE a.UserId=u.Id "
         "AND a.DirectionId=p.DirectionId AND (a.DivisionId IS NULL OR a.DivisionId=p.DivisionId)) ORDER BY p.Id")
    out = subprocess.run(["sqlcmd", "-S", ".\\SQLEXPRESS01", "-E", "-C", "-d", DB, "-h", "-1", "-W", "-Q", q],
                         capture_output=True, text=True, check=True).stdout
    return out.split()[0]


def timed(token, path):
    status, body = http("GET", f"{API}/{path}", token)   # warm-up
    times = []
    for _ in range(REPS):
        t0 = time.perf_counter()
        status, body = http("GET", f"{API}/{path}", token)
        times.append((time.perf_counter() - t0) * 1000)
    return status, len(body), statistics.median(times), min(times), max(times)


def main():
    password = os.environ["PERF_PASSWORD"]
    only = os.environ.get("ONLY")
    print(f"API {API}, DB {DB}, {REPS} sequential requests after one warm-up\n")
    print("| endpoint | role | status | bytes | median ms (min–max) |")
    print("|---|---|---:|---:|---|")
    for role, email in USERS.items():
        status, body = http("POST", f"{API}/auth/login", body={"email": email, "password": password})
        if status != 200:
            print(f"| login | {role} | {status} | | |")
            continue
        token = json.loads(body)["token"]
        paths = list(COMMON)
        projects = [H1] if role in ("Admin", "SM*") else [a_project(email)]
        for pid in projects:
            paths += [p.format(id=pid) for p in PER_PROJECT]
        for path in paths:
            if only and only not in path:
                continue
            s, size, med, lo, hi = timed(token, path)
            label = path.replace(H1, "H1")
            if len(label) > 70:
                label = label[:70]
            print(f"| `{label}` | {role} | {s} | {size:,} | **{med:.0f}** ({lo:.0f}–{hi:.0f}) |", flush=True)


if __name__ == "__main__":
    main()
