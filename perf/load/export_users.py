"""Export generated users with up to 20 in-scope project ids each, for the k6 test.

Scope mirrors the API: an ST sees the projects it initiated; reviewer roles see projects inside
their UserProjectAccess rows (direction, optionally narrowed to a division).

Usage: python export_users.py [out=users.json] [server=.\\SQLEXPRESS01] [db=SIGAO_DB_PERF]
"""
import collections
import json
import subprocess
import sys

out = sys.argv[1] if len(sys.argv) > 1 else "users.json"
server = sys.argv[2] if len(sys.argv) > 2 else ".\\SQLEXPRESS01"
db = sys.argv[3] if len(sys.argv) > 3 else "SIGAO_DB_PERF"

query = """SET NOCOUNT ON;
WITH scope AS (
  SELECT u.Email, u.Role, p.Id AS ProjectId, ROW_NUMBER() OVER (PARTITION BY u.Id ORDER BY p.Id) rn
  FROM Users u
  JOIN Projects p ON (u.Role = 'ST' AND p.InitiatorId = u.Id)
    OR (u.Role <> 'ST' AND EXISTS (SELECT 1 FROM UserProjectAccess a WHERE a.UserId = u.Id AND a.DirectionId = p.DirectionId
                                   AND (a.DivisionId IS NULL OR a.DivisionId = p.DivisionId)))
  WHERE u.Email LIKE 'perf.%@sigao.test' AND u.Role IN ('ST','SM','CE','SB','SOR','TP')
)
SELECT Email, Role, ProjectId FROM scope WHERE rn <= 20 ORDER BY Email, rn;"""

rows = subprocess.run(["sqlcmd", "-S", server, "-E", "-C", "-d", db, "-h", "-1", "-W", "-s", "|", "-Q", query],
                      capture_output=True, text=True, check=True).stdout
users = collections.OrderedDict()
for line in rows.splitlines():
    parts = line.strip().split("|")
    if len(parts) != 3:
        continue
    email, role, pid = parts
    users.setdefault(email, {"email": email, "role": role, "projects": []})["projects"].append(pid)

data = [u for u in users.values() if u["projects"]]
with open(out, "w", encoding="utf-8") as f:
    json.dump(data, f, indent=1)
print(f"{out}: {len(data)} users", collections.Counter(u["role"] for u in data))
