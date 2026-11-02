#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
if [[ $# -lt 1 || $# -gt 1 || ! $1 =~ ^([[:xdigit:]]{2}:){5}[[:xdigit:]]{2}$ ]]; then
  echo "Usage: $0 PHONE_ADDRESS" >&2
  exit 2
fi
ADDR="${1^^}"
CAPTURE="${ROOT}/scripts/capture-call-audio.sh"

echo "watching CallStateChanged on dev.gesher.Daemon (addr=${ADDR})"
echo "on Ringing/Active: runs capture-call-audio.sh"
echo

gdbus monitor --session --dest dev.gesher.Daemon --object-path /dev/gesher/Session | while IFS= read -r line; do
  echo "${line}"
  if [[ "${line}" == *CallStateChanged* ]]; then
    if [[ "${line}" == *"Ringing"* || "${line}" == *"Active"* ]]; then
      echo ">>> call signal — capturing audio stack"
      "${CAPTURE}" "${ADDR}" || true
    fi
  fi
done
