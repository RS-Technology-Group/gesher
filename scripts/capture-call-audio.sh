#!/usr/bin/env bash
set -euo pipefail

if [[ $# != 2 || $1 != --private-debug || ! $2 =~ ^([[:xdigit:]]{2}:){5}[[:xdigit:]]{2}$ ]]; then
  echo "Usage: $0 --private-debug PHONE_ADDRESS" >&2
  echo "Private debug captures include device identifiers and may change Bluetooth profiles." >&2
  exit 2
fi
umask 077
echo "Sensitive local diagnostics enabled. Do not share raw files." >&2
ADDR="${2^^}"
DEV_PATH="/org/bluez/hci0/dev_${ADDR//:/_}"
STAMP="$(date -u +%Y%m%dT%H%M%SZ)"
OUT="$(mktemp -p "${XDG_RUNTIME_DIR:?missing runtime directory}" gesher-call-audio.XXXXXXXX)"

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
} >"${OUT}" 2>&1
echo "Private report saved in the runtime directory as ${OUT##*/}"
