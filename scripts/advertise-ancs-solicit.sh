#!/usr/bin/env bash
set -euo pipefail

ANCS_UUID="7905f431-b5ce-4e99-a40f-4b1e122d00d0"
DURATION_SEC="${1:-300}"

echo "Broadcasting ANCS solicitation for ${DURATION_SEC}s."
echo "Reopen iPhone Settings → Bluetooth → (i) now (check both entries if duplicated)."

bluetoothctl <<EOF
menu advertise
clear
solicit ${ANCS_UUID}
manufacturer 0xffff 0x00 0x00
discoverable on
name on
tx-power on
duration 0
timeout 0
back
advertise peripheral
EOF

sleep "${DURATION_SEC}"

bluetoothctl <<'EOF'
advertise off
quit
EOF

echo "ANCS solicitation stopped."
