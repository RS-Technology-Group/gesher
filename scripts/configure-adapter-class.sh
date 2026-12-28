#!/usr/bin/env bash
set -euo pipefail

MAIN_CONF="${MAIN_CONF:-/etc/bluetooth/main.conf}"
BACKUP="${MAIN_CONF}.bak.gesher"
CLASS_VALUE="0x7c010c"

if [[ "${EUID}" -ne 0 ]]; then
  echo "Run as root: sudo $0" >&2
  exit 1
fi

for file in "${MAIN_CONF}" "${BACKUP}"; do
  if [[ -L "${file}" ]]; then
    echo "error: refusing to use a symbolic link: ${file}" >&2
    exit 1
  fi
done
if [[ ! -f "${MAIN_CONF}" ]]; then
  echo "error: ${MAIN_CONF} not found" >&2
  exit 1
fi

if [[ ! -f "${BACKUP}" ]]; then
  cp -p "${MAIN_CONF}" "${BACKUP}"
  echo "Backup created: ${BACKUP}"
fi

if grep -qE '^[[:space:]]*Class[[:space:]]*=' "${MAIN_CONF}"; then
  sed -i -E "s|^[[:space:]]*Class[[:space:]]*=.*|Class = ${CLASS_VALUE}|" "${MAIN_CONF}"
else
  if grep -qE '^[[:space:]]*\[General\]' "${MAIN_CONF}"; then
    sed -i -E "/^[[:space:]]*\[General\]/a Class = ${CLASS_VALUE}" "${MAIN_CONF}"
  else
    printf '\n[General]\nClass = %s\n' "${CLASS_VALUE}" >> "${MAIN_CONF}"
  fi
fi

systemctl restart bluetooth
echo "Adapter Class set to ${CLASS_VALUE}. Verify with: bluetoothctl show | grep Class"
echo "Revert: sudo cp ${BACKUP} ${MAIN_CONF} && sudo systemctl restart bluetooth"
