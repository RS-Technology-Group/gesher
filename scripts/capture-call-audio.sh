#!/usr/bin/env bash
set -euo pipefail

if [[ $# -lt 1 || $# -gt 2 || ! $1 =~ ^([[:xdigit:]]{2}:){5}[[:xdigit:]]{2}$ ]]; then
  echo "Usage: $0 PHONE_ADDRESS [OUTPUT]" >&2
  exit 2
fi
ADDR="${1^^}"
DEV_PATH="/org/bluez/hci0/dev_${ADDR//:/_}"
STAMP="$(date -u +%Y%m%dT%H%M%SZ)"
OUT="${2:-/tmp/gesher-call-audio-${STAMP}.txt}"

{
  echo "=== gesher call audio capture ${STAMP} ==="
  echo "addr=${ADDR}"
  echo
  echo "=== bluetoothctl info ==="
  bluetoothctl info "${ADDR}" || true
  echo
  echo "=== bluez ConnectProfile AG/HF/HSP ==="
  busctl --system call org.bluez "${DEV_PATH}" org.bluez.Device1 ConnectProfile s '0000111f-0000-1000-8000-00805f9b34fb' || true
  busctl --system call org.bluez "${DEV_PATH}" org.bluez.Device1 ConnectProfile s '0000111e-0000-1000-8000-00805f9b34fb' || true
  busctl --system call org.bluez "${DEV_PATH}" org.bluez.Device1 ConnectProfile s '00001108-0000-1000-8000-00805f9b34fb' || true
  echo
  echo "=== bluez tree (device) ==="
  busctl --system tree org.bluez 2>/dev/null | grep "${ADDR//:/_}" || true
  echo
  echo "=== MediaTransport* under device ==="
  while IFS= read -r path; do
    echo "-- ${path}"
    busctl --system get-property org.bluez "${path}" org.bluez.MediaTransport1 UUID 2>/dev/null || true
    busctl --system get-property org.bluez "${path}" org.bluez.MediaTransport1 State 2>/dev/null || true
  done < <(busctl --system tree org.bluez 2>/dev/null | grep -o "/org/bluez/hci0/dev_${ADDR//:/_}/[^ ]*" | sort -u || true)
  echo
  echo "=== wpctl status ==="
  wpctl status || true
  echo
  echo "=== bluez5 device inspect ==="
  while IFS= read -r id; do
    detail="$(wpctl inspect "${id}" 2>/dev/null || true)"
    if grep -q 'device.api = "bluez5"' <<<"${detail}"; then
      echo "-- device ${id}"
      echo "${detail}"
      echo
      echo "-- EnumProfile ${id}"
      pw-cli enum-params "${id}" EnumProfile 2>/dev/null || true
      echo
      echo "-- EnumRoute ${id}"
      pw-cli enum-params "${id}" EnumRoute 2>/dev/null || true
    fi
  done < <(wpctl status 2>/dev/null | sed -n 's/^ │ *\([0-9][0-9]*\)\..*/\1/p')
  echo
  echo "=== GetCallState ==="
  busctl --user call dev.gesher.Daemon /dev/gesher/Session dev.gesher.Session1 GetCallState 2>/dev/null || true
} | tee "${OUT}"

echo "wrote ${OUT}"
