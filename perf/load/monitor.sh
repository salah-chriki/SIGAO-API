#!/usr/bin/env bash
# Resource monitor for a load run. Starts three samplers in the background and stops them when
# the given duration has elapsed:
#   os.csv        typeperf: total CPU, per-process CPU (API, SQL Server, k6), available memory, disk
#   dotnet.csv    dotnet-counters: System.Runtime + ASP.NET Core hosting + Kestrel for the API process
#   sqlwaits.tsv  sys.dm_os_wait_stats cumulative snapshot every 30 s (diff consecutive rows for rates)
# Usage: [API_PORT=5010] perf/load/monitor.sh <out-dir> <duration-seconds>
# The API is the process listening on API_PORT, so another sigao.api running on another port isn't sampled instead.
set -uo pipefail
out="$1"; dur="$2"
mkdir -p "$out"
out_win="$(cygpath -w "$out")"

api_pid=$(powershell -NoProfile -Command "(Get-NetTCPConnection -State Listen -LocalPort ${API_PORT:-5010} -ErrorAction SilentlyContinue | Select-Object -First 1).OwningProcess" | tr -d '\r')
# Its performance-counter instance: sigao.api, or sigao.api#1, #2 ... when several run
api_inst=$(powershell -NoProfile -Command "(Get-Counter '\Process(sigao.api*)\ID Process').CounterSamples | Where-Object CookedValue -eq '${api_pid:-0}' | Select-Object -First 1 -ExpandProperty InstanceName" | tr -d '\r')
api_inst="${api_inst:-sigao.api}"
echo "API pid: ${api_pid:-not found} (port ${API_PORT:-5010}, counter instance $api_inst)" > "$out/monitor.txt"

samples=$(( dur / 5 ))
MSYS2_ARG_CONV_EXCL='*' typeperf -si 5 -sc "$samples" -f CSV -o "$out_win\\os.csv" -y \
  "\\Processor(_Total)\\% Processor Time" \
  "\\Process($api_inst)\\% Processor Time" \
  "\\Process(sqlservr)\\% Processor Time" \
  "\\Process(k6)\\% Processor Time" \
  "\\Process($api_inst)\\Working Set - Private" \
  "\\Memory\\Available MBytes" \
  "\\PhysicalDisk(_Total)\\% Disk Time" >/dev/null 2>&1 &
tp=$!

if [ -n "${api_pid:-}" ]; then
  dotnet-counters collect --process-id "$api_pid" --refresh-interval 5 --format csv --output "$out_win\\dotnet.csv" \
    --counters System.Runtime,Microsoft.AspNetCore.Hosting,Microsoft-AspNetCore-Server-Kestrel \
    --duration "$(printf '%02d:%02d:%02d' $((dur/3600)) $((dur%3600/60)) $((dur%60)))" >/dev/null 2>&1 &
  dc=$!
fi

(
  printf 'ts\twait_type\twaiting_tasks\twait_ms\tsignal_ms\n'
  end=$(( $(date +%s) + dur ))
  while [ "$(date +%s)" -lt "$end" ]; do
    sqlcmd -S ".\\SQLEXPRESS01" -E -C -h -1 -W -s $'\t' -Q "SET NOCOUNT ON; SELECT CONVERT(varchar(19), SYSDATETIME(), 126), wait_type, waiting_tasks_count, wait_time_ms, signal_wait_time_ms FROM sys.dm_os_wait_stats WHERE wait_time_ms > 0 AND wait_type NOT LIKE 'SLEEP%' AND wait_type NOT IN ('LAZYWRITER_SLEEP','SQLTRACE_BUFFER_FLUSH','XE_TIMER_EVENT','XE_DISPATCHER_WAIT','REQUEST_FOR_DEADLOCK_SEARCH','LOGMGR_QUEUE','CHECKPOINT_QUEUE','BROKER_TO_FLUSH','BROKER_TASK_STOP','DIRTY_PAGE_POLL','HADR_FILESTREAM_IOMGR_IOCOMPLETION','SP_SERVER_DIAGNOSTICS_SLEEP','QDS_PERSIST_TASK_MAIN_LOOP_SLEEP','QDS_ASYNC_QUEUE','WAIT_XTP_OFFLINE_CKPT_NEW_LOG','PREEMPTIVE_OS_FLUSHFILEBUFFERS','SOS_WORK_DISPATCHER','PVS_PREALLOCATE')" 2>/dev/null
    sleep 30
  done
) > "$out/sqlwaits.tsv" &
sw=$!

wait $tp ${dc:-} $sw
# summarize_k6.py reads the Process(sigao.api) columns
[ "$api_inst" = sigao.api ] || sed -i "s/Process($api_inst)/Process(sigao.api)/g" "$out/os.csv"
echo "monitor done" >> "$out/monitor.txt"
