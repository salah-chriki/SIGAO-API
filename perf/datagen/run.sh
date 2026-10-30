#!/usr/bin/env bash
# Build the perf database: clone the dev DB, write sample files, generate synthetic data, check integrity.
# Usage: perf/datagen/run.sh [Projects] [Users] [Seed]
# Env overrides: SQL_SERVER, SOURCE_DB, TARGET_DB, YEARS_BACK, ANCHOR_DATE
set -euo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
here_win="$(cygpath -w "$here" 2>/dev/null || echo "$here")"
api_root="$(cd "$here/../.." && pwd)"

PROJECTS="${1:-5000}"
USERS="${2:-400}"
SEED="${3:-1}"
SQL_SERVER="${SQL_SERVER:-.\\SQLEXPRESS01}"
SOURCE_DB="${SOURCE_DB:-SIGAO_DB_MULTI_LOT}"
TARGET_DB="${TARGET_DB:-SIGAO_DB_PERF}"
YEARS_BACK="${YEARS_BACK:-3}"
ANCHOR_DATE="${ANCHOR_DATE:-2026-10-30}"

# MSYS2_ARG_CONV_EXCL: stop Git Bash rewriting "/uploads/..." into a Windows path
# -f 65001: the scripts are UTF-8 (accented French text); sqlcmd defaults to the ANSI code page
sql() { MSYS2_ARG_CONV_EXCL='*' sqlcmd -S "$SQL_SERVER" -E -C -b -f 65001 "$@"; }

echo "== clone $SOURCE_DB -> $TARGET_DB"
sql -v SourceDb="$SOURCE_DB" TargetDb="$TARGET_DB" -i "$here_win/clone-db.sql"

echo "== sample files"
# One real PDF padded to each size; generated Documents rows point at these.
out="$api_root/uploads/documents/perf"
mkdir -p "$out"
src="$api_root/../SIGAO-3/e2e/fixtures/files/sample.pdf"
for spec in 200k:204800 1m:1048576 4m:4194304; do
  name="${spec%%:*}"; size="${spec##*:}"
  cp "$src" "$out/sample-$name.pdf"
  truncate -s "$size" "$out/sample-$name.pdf"   # zero padding after %%EOF; PDF readers ignore it
done

echo "== generate (projects=$PROJECTS users=$USERS seed=$SEED years=$YEARS_BACK anchor=$ANCHOR_DATE)"
sql -d "$TARGET_DB" -W -s "|" -i "$here_win/generate.sql" \
    -v Seed="$SEED" Projects="$PROJECTS" Users="$USERS" YearsBack="$YEARS_BACK" \
       AnchorDate="$ANCHOR_DATE" DocUrlPrefix="uploads/documents/perf"   # no leading "/": sqlcmd reads it as a switch

echo "== validate"
sql -d "$TARGET_DB" -W -s "|" -i "$here_win/validate.sql"
