#!/usr/bin/env bash
set -euo pipefail
source_root="$(cd -- "$(dirname -- "$0")/.." && pwd)"
exec python3 "$source_root/scripts/mod_tool.py" "$@"
