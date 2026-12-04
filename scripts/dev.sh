#!/usr/bin/env bash
set -euo pipefail
set -m

api_pid=""
web_pid=""

cleanup() {
  trap - EXIT INT TERM

  for pid in "$api_pid" "$web_pid"; do
    if [[ -n "$pid" ]]; then
      kill -- "-$pid" 2>/dev/null || true
    fi
  done

  sleep 0.5

  for pid in "$api_pid" "$web_pid"; do
    if [[ -n "$pid" ]]; then
      kill -KILL -- "-$pid" 2>/dev/null || true
    fi
  done

  wait 2>/dev/null || true
}

trap cleanup EXIT INT TERM

# dotnet watch reads the terminal for its hot-reload keys. As a background job
# under `set -m`, that triggers SIGTTIN and suspends the API, so keep stdin null.
dotnet watch --project src/Billz.Api/Billz.Api.csproj run --launch-profile http < /dev/null &
api_pid=$!

pnpm --dir frontend dev &
web_pid=$!

wait -n
