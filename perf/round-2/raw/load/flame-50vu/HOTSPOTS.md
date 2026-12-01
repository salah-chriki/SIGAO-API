# CPU profile at 50 VUs — not usable this round

Collected by `../../../env/run-load.sh flame flame-50vu`: `dotnet-trace collect --profile dotnet-sampled-thread-time`
for 60 s of the 50-VU plateau (dotnet-trace 10.0.750501, the version round 1 used).

**Result:** 915 s of sampled thread time over 21 threads, of which **0.1 s** is marked on-CPU managed (`CPU_TIME`)
and the rest `UNMANAGED_CODE_TIME`, while the API process used ~0.56 cores (≈ 34 s of CPU in that window, from the
bench runs' `os.csv`). The profile therefore says nothing about where API CPU goes.

**Why, as far as known:** the environment changed since round 1. This machine now has the ASP.NET Core **9.0.0**
runtime, so the API runs on .NET 9.0.0 directly; round 1 ran it rolled forward to .NET 10 (`../../../PHASE0.md`,
round 1's `raw/README.md`). With 9.0.0 the sampler classifies nearly every sample as unmanaged. Getting stacks back
needs another runtime or tool version (a download, not done without the owner's go-ahead).

**What stands in for it in Phase 1:**
- API CPU at the budget point is low: 0.56 cores at 50 VUs (`../bench50-*/SUMMARY.md`), 3.6 cores only at 400 VUs.
- `dotnet-counters` per step (`../stepped-*/SUMMARY.md`): allocation rate, GC pause %, lock contention.
- The knee's limiting resource is SQL Server query memory, not API CPU (`../stepped-extended/`: `RESOURCE_SEMAPHORE`
  13,047 s of waits; `sql-memory-grants.txt`).

`scripts/flame_summary.py` was fixed on the way (dotnet-trace ≥ 10 evented output, and the root "Process64 <command
line>" frame, which carried the run's throwaway `--Jwt:SecretKey`, is now dropped from reports).
