"""Architecture fitness function for SIGAO-API (perf engagement Phase 7, perf/REPORT.md).

Uses the lexical layer graph of api_deps_summary.py (type references aggregated by folder). Rules:
- FORBIDDEN: controllers never reach the database or the repositories directly (Controllers → Data,
  Controllers → Repositories). Today there are none.
- RATCHET: the layer-skipping references that exist today may stay, but no new ones: Services → Data (six services
  use AppDbContext instead of a repository) and Repositories → DTOs (projections such as the ADR 0002 summary and
  pending-actions rows). Delete an entry below when the reference is removed; never add one without a review.

Usage: python perf/scripts/check_api_layers.py [SIGAO-API dir]     exit 1 on a violation
"""
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).parent))
from api_deps_summary import layer_edges  # noqa: E402

FORBIDDEN = [("Controllers", "Data"), ("Controllers", "Repositories")]
KNOWN = {
    ("Services", "Data"): {
        "AuditLogService.cs → AppDbContext", "BidManager.cs → AppDbContext", "MarketService.cs → AppDbContext",
        "ProjectPropertiesService.cs → AppDbContext", "ProjectService.cs → AppDbContext",
        "UserPermissionService.cs → AppDbContext",
    },
    ("Repositories", "DTOs"): {
        "ProjectRepository.cs → ProjectKpiDto", "ProjectRepository.cs → ProjectSummaryRow",
        "ProjectRepository.cs → PendingActionProjectDto", "ProjectRepository.cs → PendingActionMarketDto",
        "ProjectRepository.cs → PendingActionContractDto",
    },
}


def main(root):
    sys.stdout.reconfigure(encoding="utf-8")  # the references contain "→"; Windows consoles default to cp1252
    files, _, _, detail = layer_edges(root)
    problems = []
    for key in FORBIDDEN:
        for ref in sorted(detail.get(key, ())):
            problems.append(f"FORBIDDEN {key[0]} → {key[1]}: {ref}")
    for key, allowed in KNOWN.items():
        found = detail.get(key, set())
        for ref in sorted(found - allowed):
            problems.append(f"NEW {key[0]} → {key[1]}: {ref} (go through the layer in between)")
        for ref in sorted(allowed - found):
            print(f"note: {key[0]} → {key[1]} '{ref}' is gone; remove it from KNOWN so it can't come back")
    for p in problems:
        print(p)
    print(f"{len(files)} files checked: " + (f"{len(problems)} layer violation(s)" if problems else
          "controllers stay off AppDbContext and the repositories; no new layer-skipping references"))
    return not problems


if __name__ == "__main__":
    sys.exit(0 if main(sys.argv[1] if len(sys.argv) > 1 else pathlib.Path(__file__).resolve().parents[2]) else 1)
