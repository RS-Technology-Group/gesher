#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
if [[ $# != 2 || $1 != --private-debug || ! $2 =~ ^([[:xdigit:]]{2}:){5}[[:xdigit:]]{2}$ ]]; then
  echo "Usage: $0 --private-debug PHONE_ADDRESS" >&2
  echo "Private debug captures include device identifiers and may change Bluetooth profiles." >&2
  exit 2
fi
umask 077
echo "Sensitive local diagnostics enabled. Do not share raw files." >&2
ADDR="${2^^}"
CAPTURE="${ROOT}/scripts/capture-call-audio.sh"

echo "watching CallStateChanged on dev.gesher.Daemon"
echo "on Ringing/Active: runs capture-call-audio.sh"
echo

gdbus monitor --session --dest dev.gesher.Daemon --object-path /dev/gesher/Session | while IFS= read -r line; do
  if [[ "${line}" == *CallStateChanged* ]]; then
    if [[ "${line}" == *"Ringing"* || "${line}" == *"Active"* ]]; then
      echo ">>> call signal - capturing audio stack"
      "${CAPTURE}" --private-debug "${ADDR}" || true
    fi
  fi
done
