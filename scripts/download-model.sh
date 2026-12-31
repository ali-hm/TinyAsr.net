#!/bin/sh
set -eu
base=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
if [ "${1:-}" = "--check" ]; then
    exec dotnet run --project "$base/tools/TinyAsr.Models" -c Release -- check
fi
exec dotnet run --project "$base/tools/TinyAsr.Models" -c Release -- install "${TINYASR_MODEL_ROOT:-$base/models}" "$@"
